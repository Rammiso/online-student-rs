namespace OnlineSrs.Api.Dtos;

public sealed record RegionResponse(byte RegionId, string RegionName);

public sealed record ZoneResponse(short ZoneId, string ZoneName);

/// <summary>The applicant's profile (US-03). The name comes from the account and is not edited here.</summary>
public sealed record ProfileRequest(
    DateOnly? DateOfBirth,
    string? Gender,
    string? Phone,
    short? ZoneId,
    string? PreviousSchool,
    int? GraduationYear,
    decimal? Grade12Result);

public sealed record ProfileResponse(
    int UserId,
    string FullName,
    string Email,
    DateOnly DateOfBirth,
    string Gender,
    string Phone,
    byte RegionId,
    string RegionName,
    short ZoneId,
    string ZoneName,
    string PreviousSchool,
    int GraduationYear,
    decimal Grade12Result,
    DateTime UpdatedAt);

/// <summary>One intake as an applicant sees it when browsing (US-04).</summary>
public sealed record OpenProgramResponse(
    int IntakeId,
    int ProgramId,
    string ProgramName,
    string DepartmentName,
    int DurationYears,
    decimal MinGrade12Result,
    IReadOnlyList<DocumentTypeResponse> RequiredDocuments,
    string AcademicYear,
    DateOnly StartDate,
    DateOnly ApplicationDeadline,
    int SeatsLeft,
    bool IsOpen);
