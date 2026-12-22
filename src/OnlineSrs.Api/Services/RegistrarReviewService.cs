using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public sealed record QueueFilter(int? ProgramId, byte? StatusId, DateOnly? SubmittedFrom, DateOnly? SubmittedTo, int Page, int PageSize, bool Descending);

public interface IRegistrarReviewService
{
    Task<PagedResult<QueueItem>> QueueAsync(QueueFilter filter, CancellationToken ct);
    Task<RegistrarApplicationDetail> GetAsync(int applicationId, CancellationToken ct);
    Task<RegistrarApplicationDetail> OpenReviewAsync(int applicationId, CancellationToken ct);
    Task<ApplicationDocumentResponse> VerifyDocumentAsync(int applicationId, int documentId, VerifyDocumentRequest request, CancellationToken ct);
    Task<RegistrarApplicationDetail> ReturnAsync(int applicationId, string? note, CancellationToken ct);
    Task<RegistrarApplicationDetail> RejectAsync(int applicationId, string? reason, CancellationToken ct);
    Task<RegistrarApplicationDetail> ApproveAsync(int applicationId, CancellationToken ct);
    Task<RegistrarApplicationDetail> WaitlistAsync(int applicationId, CancellationToken ct);
}

/// <summary>The registrar side: review queue, document checks and decisions (US-12 to US-15).</summary>
public sealed class RegistrarReviewService(
    AppDbContext db, ICurrentUser currentUser, ApplicationDetailLoader loader, ApplicationWorkflowService workflow, TimeProvider clock)
    : IRegistrarReviewService
{
    /// <summary>Applications the registrar can see: everything that has left the draft stage.</summary>
    private IQueryable<Application> Visible() => db.Applications.Where(a => a.StatusId != StatusIds.Draft);

    public async Task<PagedResult<QueueItem>> QueueAsync(QueueFilter f, CancellationToken ct)
    {
        if (f.StatusId is not null && f.StatusId is not (StatusIds.Submitted or StatusIds.UnderReview))
        {
            throw new AppException(StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed,
                "The queue shows only Submitted (2) and Under Review (3) applications.");
        }

        var query = db.Applications.AsNoTracking()
            .Where(a => a.StatusId == StatusIds.Submitted || a.StatusId == StatusIds.UnderReview);
        if (f.StatusId is { } status) query = query.Where(a => a.StatusId == status);
        if (f.ProgramId is { } programId) query = query.Where(a => a.Intake.ProgramId == programId);
        if (f.SubmittedFrom is { } from) query = query.Where(a => a.SubmittedAt >= from.ToDateTime(TimeOnly.MinValue));
        if (f.SubmittedTo is { } to) query = query.Where(a => a.SubmittedAt < to.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var total = await query.CountAsync(ct);
        var ordered = f.Descending
            ? query.OrderByDescending(a => a.SubmittedAt).ThenByDescending(a => a.ApplicationId)
            : query.OrderBy(a => a.SubmittedAt).ThenBy(a => a.ApplicationId);

        var items = await ordered.Skip((f.Page - 1) * f.PageSize).Take(f.PageSize)
            .Select(a => new QueueItem(a.ApplicationId, a.TrackingNumber, a.Applicant.FullName, a.Intake.ProgramId,
                a.Intake.Program.ProgramName, a.Intake.AcademicYear, a.StatusId, a.Status.StatusName, a.SubmittedAt))
            .ToListAsync(ct);

        return new PagedResult<QueueItem>(items, f.Page, f.PageSize, total);
    }

    public async Task<RegistrarApplicationDetail> GetAsync(int applicationId, CancellationToken ct)
    {
        var detail = await loader.LoadAsync(Visible().Where(a => a.ApplicationId == applicationId), ct);

        var applicant = await db.Applications.AsNoTracking().Where(a => a.ApplicationId == applicationId)
            .Select(a => new
            {
                a.ApplicantId,
                a.Applicant.FullName,
                a.Applicant.Email,
                a.Applicant.NationalId,
                Min = a.Intake.Program.MinGrade12Result
            }).SingleAsync(ct);
        var profile = await db.ApplicantProfiles.AsNoTracking().Where(p => p.UserId == applicant.ApplicantId)
            .Select(p => new { p.DateOfBirth, p.Gender, p.Phone, Region = p.Zone.Region.RegionName, Zone = p.Zone.ZoneName,
                p.PreviousSchool, p.GraduationYear, p.Grade12Result })
            .SingleOrDefaultAsync(ct);

        var info = new ApplicantInfo(applicant.ApplicantId, applicant.FullName, applicant.Email, applicant.NationalId,
            profile?.DateOfBirth, profile?.Gender, profile?.Phone, profile?.Region, profile?.Zone, profile?.PreviousSchool,
            profile?.GraduationYear, profile?.Grade12Result, applicant.Min,
            profile is null ? null : EligibilityPolicy.MeetsMinimum(profile.Grade12Result, applicant.Min));
        return new RegistrarApplicationDetail(detail, info);
    }

    public async Task<RegistrarApplicationDetail> OpenReviewAsync(int applicationId, CancellationToken ct)
    {
        var app = await FindTrackedAsync(applicationId, ct);
        if (app.StatusId == StatusIds.UnderReview)
        {
            return await GetAsync(applicationId, ct); // already open: nothing changes
        }

        await workflow.ChangeStatusAsync(app, StatusIds.UnderReview, currentUser.UserId, null, ct);
        await db.SaveChangesAsync(ct);
        await workflow.SendPendingEmailsAsync(ct);
        return await GetAsync(applicationId, ct);
    }

    public async Task<ApplicationDocumentResponse> VerifyDocumentAsync(
        int applicationId, int documentId, VerifyDocumentRequest request, CancellationToken ct)
    {
        var app = await FindTrackedAsync(applicationId, ct);
        if (app.StatusId != StatusIds.UnderReview)
        {
            throw new AppException(StatusCodes.Status409Conflict, "NOT_UNDER_REVIEW",
                "Documents can be checked only while the application is Under Review. Open the review first.");
        }

        var document = await db.ApplicationDocuments.Include(d => d.DocumentType)
            .SingleOrDefaultAsync(d => d.DocumentId == documentId && d.ApplicationId == applicationId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Document not found.");

        var note = request.Note?.Trim();
        if (request.Status == "Not Valid" && string.IsNullOrEmpty(note))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "NOTE_REQUIRED",
                "A note is required when a document is marked Not Valid.");
        }

        document.VerificationStatus = request.Status!;
        document.ReviewNote = string.IsNullOrEmpty(note) ? null : note;
        document.VerifiedBy = currentUser.UserId;
        document.VerifiedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);

        return new ApplicationDocumentResponse(document.DocumentId, document.DocumentTypeId, document.DocumentType.DocumentName,
            document.OriginalFileName, document.FileSizeKb, document.UploadedAt, document.VerificationStatus,
            document.ReviewNote, document.VerificationStatus == "Not Valid");
    }

    public async Task<RegistrarApplicationDetail> ReturnAsync(int applicationId, string? note, CancellationToken ct)
    {
        var app = await FindTrackedAsync(applicationId, ct);
        await workflow.ChangeStatusAsync(app, StatusIds.ReturnedForCorrection, currentUser.UserId, note, ct);

        if (!await db.ApplicationDocuments.AnyAsync(d => d.ApplicationId == applicationId && d.VerificationStatus == "Not Valid", ct))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "FLAGGED_DOCUMENT_REQUIRED",
                "Mark at least one document Not Valid before you return the application.");
        }

        await db.SaveChangesAsync(ct);
        await workflow.SendPendingEmailsAsync(ct);
        return await GetAsync(applicationId, ct);
    }

    public async Task<RegistrarApplicationDetail> RejectAsync(int applicationId, string? reason, CancellationToken ct)
    {
        var app = await FindTrackedAsync(applicationId, ct);
        await workflow.ChangeStatusAsync(app, StatusIds.Rejected, currentUser.UserId, reason, ct);
        await db.SaveChangesAsync(ct);
        await workflow.SendPendingEmailsAsync(ct);
        return await GetAsync(applicationId, ct);
    }

    public async Task<RegistrarApplicationDetail> WaitlistAsync(int applicationId, CancellationToken ct)
    {
        var app = await FindTrackedAsync(applicationId, ct);
        await workflow.ChangeStatusAsync(app, StatusIds.Waitlisted, currentUser.UserId, null, ct);
        app.WaitlistedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        await workflow.SendPendingEmailsAsync(ct);
        return await GetAsync(applicationId, ct);
    }

    /// <summary>
    /// Approval counts the seats and changes the status in one transaction. The Intake row is locked first, so two
    /// registrars cannot take the last seat together (BR-03).
    /// </summary>
    public async Task<RegistrarApplicationDetail> ApproveAsync(int applicationId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var app = await FindTrackedAsync(applicationId, ct);
        await workflow.EnsureTransitionAllowedAsync(app.StatusId, StatusIds.Approved, ct);

        var intake = (await db.Intakes.FromSqlInterpolated(
                $"SELECT * FROM Intake WITH (UPDLOCK, ROWLOCK) WHERE IntakeId = {app.IntakeId}")
            .AsNoTracking().ToListAsync(ct)).Single();

        await EnsureAllRequiredDocumentsVerifiedAsync(app, intake.ProgramId, ct);

        var seatsUsed = await db.Applications.TakingASeat().CountAsync(a => a.IntakeId == app.IntakeId, ct);
        if (!SeatCapacity.CanApprove(intake.Capacity, seatsUsed))
        {
            throw new AppException(StatusCodes.Status409Conflict, "BR-03",
                $"The intake is full ({seatsUsed} of {intake.Capacity} seats are taken). Put the application on the waitlist instead.",
                new Dictionary<string, object?> { ["suggestedAction"] = "waitlist" });
        }

        await workflow.ChangeStatusAsync(app, StatusIds.Approved, currentUser.UserId, null, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await workflow.SendPendingEmailsAsync(ct);
        return await GetAsync(applicationId, ct);
    }

    private async Task EnsureAllRequiredDocumentsVerifiedAsync(Application app, int programId, CancellationToken ct)
    {
        var required = await db.ProgramRequirements.AsNoTracking().Where(r => r.ProgramId == programId)
            .Select(r => new { r.DocumentTypeId, r.DocumentType.DocumentName }).ToListAsync(ct);
        var verified = await db.ApplicationDocuments.AsNoTracking()
            .Where(d => d.ApplicationId == app.ApplicationId && d.VerificationStatus == "Verified")
            .Select(d => d.DocumentTypeId).ToListAsync(ct);

        var notVerified = required.Where(r => !verified.Contains(r.DocumentTypeId)).Select(r => r.DocumentName).ToList();
        if (notVerified.Count > 0)
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-04",
                $"Every required document must be Verified before approval. Not verified: {string.Join(", ", notVerified)}.",
                new Dictionary<string, object?> { ["unverifiedDocuments"] = notVerified });
        }
    }

    private async Task<Application> FindTrackedAsync(int applicationId, CancellationToken ct) =>
        await Visible().SingleOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No application was found.");
}
