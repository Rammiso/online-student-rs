namespace OnlineSrs.Api.Dtos;

public sealed record NotificationResponse(
    int NotificationId,
    int ApplicationId,
    string TrackingNumber,
    string Message,
    bool IsRead,
    DateTime CreatedAt,
    string EmailStatus);

public sealed record UnreadCountResponse(int Count);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

/// <summary>One row of the registrar review queue (US-12).</summary>
public sealed record QueueItem(
    int ApplicationId,
    string TrackingNumber,
    string ApplicantName,
    int ProgramId,
    string ProgramName,
    string AcademicYear,
    byte StatusId,
    string Status,
    DateTime? SubmittedAt);

/// <summary>The applicant as the registrar sees them. Profile fields are null if the profile was never saved.</summary>
public sealed record ApplicantInfo(
    int UserId,
    string FullName,
    string Email,
    string? NationalId,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Phone,
    string? RegionName,
    string? ZoneName,
    string? PreviousSchool,
    int? GraduationYear,
    decimal? Grade12Result,
    decimal MinGrade12Result,
    bool? MeetsMinimum);

public sealed record RegistrarApplicationDetail(ApplicationDetail Application, ApplicantInfo Applicant);

/// <summary>Status is "Verified" or "Not Valid". A note is required for "Not Valid".</summary>
public sealed record VerifyDocumentRequest(string? Status, string? Note);

public sealed record ReturnRequest(string? Note);

public sealed record RejectRequest(string? Reason);
