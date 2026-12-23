namespace OnlineSrs.Api.Dtos;

public sealed record DepartmentRequest(string? DepartmentName);

public sealed record DepartmentResponse(short DepartmentId, string DepartmentName);

public sealed record DocumentTypeResponse(short DocumentTypeId, string DocumentName);

/// <summary>Program details. Required documents are set separately with PUT .../requirements.</summary>
public sealed record ProgramRequest(short? DepartmentId, string? ProgramName, int? DurationYears, decimal? MinGrade12Result);

public sealed record ProgramRequirementsRequest(List<short>? DocumentTypeIds);

public sealed record ProgramResponse(
    int ProgramId,
    short DepartmentId,
    string DepartmentName,
    string ProgramName,
    int DurationYears,
    decimal MinGrade12Result,
    bool IsActive,
    IReadOnlyList<DocumentTypeResponse> RequiredDocuments);

public sealed record IntakeCreateRequest(int? ProgramId, string? AcademicYear, DateOnly? StartDate, DateOnly? ApplicationDeadline, int? Capacity);

public sealed record IntakeUpdateRequest(string? AcademicYear, DateOnly? StartDate, DateOnly? ApplicationDeadline, int? Capacity);

/// <summary>An intake with its derived values: seats used and left, and whether it is open today.</summary>
public sealed record IntakeResponse(
    int IntakeId,
    int ProgramId,
    string ProgramName,
    string AcademicYear,
    DateOnly StartDate,
    DateOnly ApplicationDeadline,
    int Capacity,
    int SeatsUsed,
    int SeatsLeft,
    bool IsOpen);
