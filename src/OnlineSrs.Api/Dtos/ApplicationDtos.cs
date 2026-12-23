namespace OnlineSrs.Api.Dtos;

public sealed record StartApplicationRequest(int? IntakeId);

public sealed record ApplicationSummary(
    int ApplicationId,
    string TrackingNumber,
    int IntakeId,
    string ProgramName,
    string AcademicYear,
    byte StatusId,
    string Status,
    DateTime CreatedAt,
    DateTime? SubmittedAt);

public sealed record ApplicationDocumentResponse(
    int DocumentId,
    short DocumentTypeId,
    string DocumentName,
    string OriginalFileName,
    int FileSizeKb,
    DateTime UploadedAt,
    string VerificationStatus,
    string? ReviewNote,
    bool IsFlagged);

/// <summary>One status change for the timeline (US-08).</summary>
public sealed record TimelineEntry(string? FromStatus, string ToStatus, DateTime ChangedAt, string? Note);

public sealed record ApplicationDetail(
    int ApplicationId,
    string TrackingNumber,
    int IntakeId,
    string ProgramName,
    string AcademicYear,
    DateOnly ApplicationDeadline,
    byte StatusId,
    string Status,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    IReadOnlyList<DocumentTypeResponse> RequiredDocuments,
    IReadOnlyList<ApplicationDocumentResponse> Documents,
    IReadOnlyList<ApplicationDocumentResponse> FlaggedDocuments,
    IReadOnlyList<TimelineEntry> Timeline,
    string? StudentId,
    bool CanRespondToSeat,
    bool CanDownloadAdmissionLetter);
