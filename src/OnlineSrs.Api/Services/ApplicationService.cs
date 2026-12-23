using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public interface IApplicationService
{
    Task<ApplicationDetail> StartAsync(int intakeId, CancellationToken ct);
    Task<IReadOnlyList<ApplicationSummary>> ListAsync(CancellationToken ct);
    Task<ApplicationDetail> GetAsync(int applicationId, CancellationToken ct);
    Task<ApplicationDetail> GetByTrackingAsync(string trackingNumber, CancellationToken ct);
    Task<ApplicationDetail> SubmitAsync(int applicationId, CancellationToken ct);
}

public sealed class ApplicationService(
    AppDbContext db, ApplicationAccess access, ApplicationDetailLoader loader, ApplicationWorkflowService workflow, TimeProvider clock)
    : IApplicationService
{
    private const int MaxTrackingNumberAttempts = 5;

    public async Task<ApplicationDetail> StartAsync(int intakeId, CancellationToken ct)
    {
        var applicantId = access.UserId;

        var intake = await db.Intakes.AsNoTracking().Include(i => i.Program)
            .SingleOrDefaultAsync(i => i.IntakeId == intakeId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Intake not found.");

        if (!intake.Program.IsActive)
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "PROGRAM_INACTIVE",
                "This program is not accepting new applications.");
        }

        if (!DeadlinePolicy.CanStart(intake.ApplicationDeadline, IntakeAvailability.TodayUtc(clock)))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-02",
                $"The application deadline for this intake was {intake.ApplicationDeadline:yyyy-MM-dd}. New applications are closed.");
        }

        var existing = await db.Applications.AsNoTracking()
            .Where(a => a.ApplicantId == applicantId && a.IntakeId == intakeId
                        && a.StatusId != StatusIds.Rejected && a.StatusId != StatusIds.Declined)
            .Select(a => a.TrackingNumber).FirstOrDefaultAsync(ct);
        if (existing is not null)
        {
            throw ActiveApplicationExists(existing);
        }

        if (!await db.ApplicantProfiles.AnyAsync(p => p.UserId == applicantId, ct))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "PROFILE_REQUIRED",
                "Save your profile (including your Grade 12 result) before you start an application.");
        }

        var applicationId = await CreateDraftAsync(applicantId, intakeId, ct);
        return await GetAsync(applicationId, ct);
    }

    /// <summary>Saves the draft and its first history row in one transaction. A repeated tracking number is retried.</summary>
    private async Task<int> CreateDraftAsync(int applicantId, int intakeId, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            try
            {
                var application = new Application
                {
                    TrackingNumber = TrackingNumberGenerator.Generate(clock),
                    ApplicantId = applicantId,
                    IntakeId = intakeId,
                    StatusId = StatusIds.Draft
                };
                db.Applications.Add(application);
                await db.SaveChangesAsync(ct);

                db.ApplicationStatusHistories.Add(new ApplicationStatusHistory
                {
                    ApplicationId = application.ApplicationId,
                    FromStatusId = null,
                    ToStatusId = StatusIds.Draft,
                    ChangedBy = applicantId
                });
                await db.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);
                return application.ApplicationId;
            }
            catch (DbUpdateException ex) when (DuplicateCheck.IsUniqueViolation(ex, "UX_Application_Active"))
            {
                // Two requests passed the pre-check together. The index let only one through (BR-01).
                throw ActiveApplicationExists(null);
            }
            catch (DbUpdateException ex) when (DuplicateCheck.IsUniqueViolation(ex, "UX_Application_TrackingNumber")
                                               && attempt < MaxTrackingNumberAttempts)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    public async Task<IReadOnlyList<ApplicationSummary>> ListAsync(CancellationToken ct) =>
        await access.Owned().AsNoTracking()
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.ApplicationId)
            .Select(a => new ApplicationSummary(a.ApplicationId, a.TrackingNumber, a.IntakeId, a.Intake.Program.ProgramName,
                a.Intake.AcademicYear, a.StatusId, a.Status.StatusName, a.CreatedAt, a.SubmittedAt))
            .ToListAsync(ct);

    public async Task<ApplicationDetail> GetAsync(int applicationId, CancellationToken ct) =>
        await loader.LoadAsync(access.Owned().Where(a => a.ApplicationId == applicationId), ct);

    public async Task<ApplicationDetail> GetByTrackingAsync(string trackingNumber, CancellationToken ct)
    {
        var number = TrackingNumberGenerator.Normalize(trackingNumber);
        return await loader.LoadAsync(access.Owned().Where(a => a.TrackingNumber == number), ct);
    }

    /// <summary>Submits a draft, or resubmits a returned application (US-07, US-09).</summary>
    public async Task<ApplicationDetail> SubmitAsync(int applicationId, CancellationToken ct)
    {
        var app = await access.Owned().Include(a => a.Intake).ThenInclude(i => i.Program)
            .SingleOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No application was found.");

        if (!EditableStatusPolicy.CanEdit(app.StatusId))
        {
            throw new AppException(StatusCodes.Status409Conflict, "BR-05",
                "This application has already been submitted and is locked.");
        }

        if (!DeadlinePolicy.CanSubmit(app.StatusId, app.Intake.ApplicationDeadline, IntakeAvailability.TodayUtc(clock)))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-02",
                $"The application deadline for this intake was {app.Intake.ApplicationDeadline:yyyy-MM-dd}. The application can no longer be submitted.");
        }

        var required = await db.ProgramRequirements.AsNoTracking().Where(r => r.ProgramId == app.Intake.ProgramId)
            .Select(r => new { r.DocumentTypeId, r.DocumentType.DocumentName }).ToListAsync(ct);
        var uploaded = await db.ApplicationDocuments.AsNoTracking().Where(d => d.ApplicationId == applicationId)
            .Select(d => new { d.DocumentTypeId, d.VerificationStatus }).ToListAsync(ct);

        var missing = required.Where(r => uploaded.All(u => u.DocumentTypeId != r.DocumentTypeId))
            .Select(r => r.DocumentName).ToList();
        if (missing.Count > 0)
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-04",
                $"Upload every required document before you submit. Missing: {string.Join(", ", missing)}.",
                new Dictionary<string, object?> { ["missingDocuments"] = missing });
        }

        if (app.StatusId == StatusIds.ReturnedForCorrection)
        {
            var flagged = required.Where(r => uploaded.Any(u => u.DocumentTypeId == r.DocumentTypeId && u.VerificationStatus == "Not Valid"))
                .Select(r => r.DocumentName).ToList();
            if (flagged.Count > 0)
            {
                throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-04",
                    $"Replace the documents marked Not Valid before you resubmit: {string.Join(", ", flagged)}.",
                    new Dictionary<string, object?> { ["flaggedDocuments"] = flagged });
            }
        }

        var grade = await db.ApplicantProfiles.AsNoTracking().Where(p => p.UserId == app.ApplicantId)
            .Select(p => (decimal?)p.Grade12Result).SingleOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status422UnprocessableEntity, "PROFILE_REQUIRED",
                "Save your profile (including your Grade 12 result) before you submit.");
        var minimum = app.Intake.Program.MinGrade12Result;
        if (!EligibilityPolicy.MeetsMinimum(grade, minimum))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "ELIGIBILITY",
                $"Your Grade 12 result ({grade:0.##}) is below the minimum required for this program ({minimum:0.##}).",
                new Dictionary<string, object?> { ["minGrade12Result"] = minimum });
        }

        await workflow.ChangeStatusAsync(app, StatusIds.Submitted, app.ApplicantId, null, ct);
        app.SubmittedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct); // application, history and notification are saved together
        await workflow.SendPendingEmailsAsync(ct);

        return await GetAsync(applicationId, ct);
    }


    private static AppException ActiveApplicationExists(string? trackingNumber) =>
        new(StatusCodes.Status409Conflict, "BR-01",
            trackingNumber is null
                ? "You already have an active application for this intake."
                : $"You already have an active application for this intake ({trackingNumber}).");
}
