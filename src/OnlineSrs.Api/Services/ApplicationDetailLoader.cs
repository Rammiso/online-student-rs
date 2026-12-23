using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

/// <summary>Builds the application detail (status, documents, flagged documents, timeline). Used for applicants and registrars.</summary>
public sealed class ApplicationDetailLoader(AppDbContext db)
{
    /// <summary>Loads the one application the query selects. The caller has already limited the query to what the user may see.</summary>
    public async Task<ApplicationDetail> LoadAsync(IQueryable<Application> query, CancellationToken ct)
    {
        var app = await query.AsNoTracking()
            .Select(a => new
            {
                a.ApplicationId, a.TrackingNumber, a.IntakeId, a.Intake.ProgramId,
                a.Intake.Program.ProgramName, a.Intake.AcademicYear, a.Intake.ApplicationDeadline,
                a.StatusId, Status = a.Status.StatusName, a.CreatedAt, a.SubmittedAt
            })
            .SingleOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No application was found.");

        var required = await db.ProgramRequirements.AsNoTracking()
            .Where(r => r.ProgramId == app.ProgramId).OrderBy(r => r.DocumentTypeId)
            .Select(r => new DocumentTypeResponse(r.DocumentType.DocumentTypeId, r.DocumentType.DocumentName))
            .ToListAsync(ct);

        var documents = await db.ApplicationDocuments.AsNoTracking()
            .Where(d => d.ApplicationId == app.ApplicationId).OrderBy(d => d.DocumentTypeId)
            .Select(d => new ApplicationDocumentResponse(d.DocumentId, d.DocumentTypeId, d.DocumentType.DocumentName,
                d.OriginalFileName, d.FileSizeKb, d.UploadedAt, d.VerificationStatus, d.ReviewNote,
                d.VerificationStatus == "Not Valid"))
            .ToListAsync(ct);

        var timeline = await db.ApplicationStatusHistories.AsNoTracking()
            .Where(h => h.ApplicationId == app.ApplicationId).OrderBy(h => h.ChangedAt).ThenBy(h => h.HistoryId)
            .Select(h => new TimelineEntry(h.FromStatus == null ? null : h.FromStatus.StatusName, h.ToStatus.StatusName,
                h.ChangedAt, h.Note))
            .ToListAsync(ct);

        var studentId = await db.Enrollments.AsNoTracking().Where(e => e.ApplicationId == app.ApplicationId)
            .Select(e => e.StudentId).SingleOrDefaultAsync(ct);

        return new ApplicationDetail(app.ApplicationId, app.TrackingNumber, app.IntakeId, app.ProgramName, app.AcademicYear,
            app.ApplicationDeadline, app.StatusId, app.Status, app.CreatedAt, app.SubmittedAt,
            required, documents, documents.Where(d => d.IsFlagged).ToList(), timeline,
            studentId, SeatResponsePolicy.CanRespondToSeat(app.StatusId), SeatResponsePolicy.CanDownloadAdmissionLetter(app.StatusId));
    }

}
