namespace OnlineSrs.Api.Dtos;

public sealed record StatusCount(byte StatusId, string Status, int Count);

/// <summary>One intake: applications per status, and seats used against capacity (US-21).</summary>
public sealed record ReportRow(
    int IntakeId,
    int ProgramId,
    string ProgramName,
    string AcademicYear,
    int Capacity,
    int SeatsUsed,
    int SeatsLeft,
    int TotalApplications,
    IReadOnlyList<StatusCount> CountsByStatus);

/// <summary>The report. When there are no applications, <c>IsEmpty</c> is true and <c>Message</c> explains it (US-21 AC3).</summary>
public sealed record ApplicationReport(
    DateTime GeneratedAtUtc,
    int? IntakeId,
    bool IsEmpty,
    string? Message,
    IReadOnlyList<ReportRow> Rows);
