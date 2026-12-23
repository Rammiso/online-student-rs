using System.Text;
using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Export;
using OnlineSrs.Api.Infrastructure.Pdf;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public sealed record ExportFile(byte[] Content, string ContentType, string FileName);

public interface IReportService
{
    Task<ApplicationReport> GetApplicationReportAsync(int? intakeId, CancellationToken ct);
    Task<ExportFile> ExportAsync(int? intakeId, string format, CancellationToken ct);
}

/// <summary>
/// One report query for the screen and for both exports (US-21, US-22). Nothing here is stored: the figures are counted
/// from Application, Intake, Program and ApplicationStatus (Deliverable 2, section 2.5).
/// </summary>
public sealed class ReportService(AppDbContext db, TimeProvider clock) : IReportService
{
    public async Task<ApplicationReport> GetApplicationReportAsync(int? intakeId, CancellationToken ct)
    {
        if (intakeId is { } id && !await db.Intakes.AnyAsync(i => i.IntakeId == id, ct))
        {
            throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Intake not found.");
        }

        var statuses = await db.ApplicationStatuses.AsNoTracking().OrderBy(s => s.StatusId)
            .Select(s => new { s.StatusId, s.StatusName }).ToListAsync(ct);

        var intakes = await db.Intakes.AsNoTracking().Where(i => intakeId == null || i.IntakeId == intakeId)
            .Select(i => new { i.IntakeId, i.ProgramId, i.Program.ProgramName, i.AcademicYear, i.Capacity })
            .ToListAsync(ct);

        var counts = await db.Applications.AsNoTracking().Where(a => intakeId == null || a.IntakeId == intakeId)
            .GroupBy(a => new { a.IntakeId, a.StatusId })
            .Select(g => new { g.Key.IntakeId, g.Key.StatusId, Count = g.Count() })
            .ToListAsync(ct);

        var rows = intakes
            .OrderBy(i => i.ProgramName).ThenByDescending(i => i.AcademicYear)
            .Select(i =>
            {
                var byStatus = statuses.Select(s => new StatusCount(s.StatusId, s.StatusName,
                    counts.Where(c => c.IntakeId == i.IntakeId && c.StatusId == s.StatusId).Sum(c => c.Count))).ToList();
                var seatsUsed = byStatus.Where(c => c.StatusId is Data.Entities.StatusIds.Approved or Data.Entities.StatusIds.Enrolled).Sum(c => c.Count);
                return new ReportRow(i.IntakeId, i.ProgramId, i.ProgramName, i.AcademicYear, i.Capacity, seatsUsed,
                    IntakeAvailability.SeatsLeft(i.Capacity, seatsUsed), byStatus.Sum(c => c.Count), byStatus);
            })
            .ToList();

        var isEmpty = rows.All(r => r.TotalApplications == 0);
        return new ApplicationReport(clock.GetUtcNow().UtcDateTime, intakeId, isEmpty,
            isEmpty ? "No applications have been made for this intake yet." : null, rows);
    }

    public async Task<ExportFile> ExportAsync(int? intakeId, string format, CancellationToken ct)
    {
        var report = await GetApplicationReportAsync(intakeId, ct);
        var stamp = report.GeneratedAtUtc.ToString("yyyyMMdd-HHmm");
        var statusNames = report.Rows.FirstOrDefault()?.CountsByStatus.Select(c => c.Status).ToList()
                          ?? (await db.ApplicationStatuses.OrderBy(s => s.StatusId).Select(s => s.StatusName).ToListAsync(ct));

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return new ExportFile(PdfDocuments.Report(report, statusNames), "application/pdf", $"applications-report-{stamp}.pdf");
        }

        var lines = new List<IEnumerable<object?>>
        {
            new object?[] { "Program", "Academic year", "Capacity", "Seats used", "Seats left", "Total applications" }.Concat(statusNames).ToList()
        };
        lines.AddRange(report.Rows.Select(r => (IEnumerable<object?>)new object?[]
            { r.ProgramName, r.AcademicYear, r.Capacity, r.SeatsUsed, r.SeatsLeft, r.TotalApplications }
            .Concat(r.CountsByStatus.Select(c => (object?)c.Count)).ToList()));

        // The byte order mark makes Excel read the file as UTF-8.
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(CsvWriter.Write(lines))).ToArray();
        return new ExportFile(bytes, "text/csv", $"applications-report-{stamp}.csv");
    }
}
