using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Pdf;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public sealed record AdmissionLetterFile(byte[] Content, string FileName);

public interface IAdmissionLetterService
{
    Task<AdmissionLetterFile> BuildAsync(int applicationId, CancellationToken ct);
}

/// <summary>Builds the admission letter when it is asked for. The PDF is not stored (Deliverable 2, section 2.5).</summary>
public sealed class AdmissionLetterService(ApplicationAccess access, Data.AppDbContext db, TimeProvider clock) : IAdmissionLetterService
{
    public async Task<AdmissionLetterFile> BuildAsync(int applicationId, CancellationToken ct)
    {
        var data = await access.Owned().AsNoTracking().Where(a => a.ApplicationId == applicationId)
            .Select(a => new
            {
                a.TrackingNumber,
                a.StatusId,
                Status = a.Status.StatusName,
                ApplicantName = a.Applicant.FullName,
                Program = a.Intake.Program.ProgramName,
                Department = a.Intake.Program.Department.DepartmentName,
                a.Intake.Program.DurationYears,
                a.Intake.AcademicYear,
                a.Intake.StartDate
            }).SingleOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No application was found.");

        if (!SeatResponsePolicy.CanDownloadAdmissionLetter(data.StatusId))
        {
            throw new AppException(StatusCodes.Status409Conflict, "LETTER_NOT_AVAILABLE",
                $"The admission letter is available for Approved and Enrolled applications. This application is {data.Status}.");
        }

        var studentId = await db.Enrollments.AsNoTracking().Where(e => e.ApplicationId == applicationId)
            .Select(e => e.StudentId).SingleOrDefaultAsync(ct);

        var pdf = PdfDocuments.AdmissionLetter(new AdmissionLetterModel(
            data.ApplicantName, data.Program, data.Department, data.DurationYears, data.AcademicYear, data.StartDate,
            data.TrackingNumber, studentId, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)));
        return new AdmissionLetterFile(pdf, $"admission-letter-{data.TrackingNumber}.pdf");
    }
}
