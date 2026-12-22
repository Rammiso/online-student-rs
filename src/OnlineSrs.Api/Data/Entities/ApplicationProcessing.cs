namespace OnlineSrs.Api.Data.Entities;

public class ApplicationStatus
{
    public byte StatusId { get; set; }
    public string StatusName { get; set; } = null!;
    public bool IsFinal { get; set; }
}

public class StatusTransition
{
    public byte FromStatusId { get; set; }
    public byte ToStatusId { get; set; }

    public ApplicationStatus FromStatus { get; set; } = null!;
    public ApplicationStatus ToStatus { get; set; } = null!;
}

public class Application
{
    public int ApplicationId { get; set; }
    public string TrackingNumber { get; set; } = null!;
    public int ApplicantId { get; set; }
    public int IntakeId { get; set; }
    public byte StatusId { get; set; } = StatusIds.Draft;
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? WaitlistedAt { get; set; }

    public UserAccount Applicant { get; set; } = null!;
    public Intake Intake { get; set; } = null!;
    public ApplicationStatus Status { get; set; } = null!;
}

public class ApplicationDocument
{
    public int DocumentId { get; set; }
    public int ApplicationId { get; set; }
    public short DocumentTypeId { get; set; }
    public string OriginalFileName { get; set; } = null!;
    public string StoredFilePath { get; set; } = null!;
    public string FileExtension { get; set; } = null!;
    public int FileSizeKb { get; set; }
    public DateTime UploadedAt { get; set; }
    public string VerificationStatus { get; set; } = "Pending";
    public string? ReviewNote { get; set; }
    public int? VerifiedBy { get; set; }
    public DateTime? VerifiedAt { get; set; }

    public Application Application { get; set; } = null!;
    public DocumentType DocumentType { get; set; } = null!;
    public UserAccount? Verifier { get; set; }
}

public class ApplicationStatusHistory
{
    public int HistoryId { get; set; }
    public int ApplicationId { get; set; }
    public byte? FromStatusId { get; set; }
    public byte ToStatusId { get; set; }
    public int? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Note { get; set; }

    public Application Application { get; set; } = null!;
    public ApplicationStatus? FromStatus { get; set; }
    public ApplicationStatus ToStatus { get; set; } = null!;
    public UserAccount? ChangedByUser { get; set; }
}

/// <summary>The fixed ApplicationStatus ids (Deliverable 2, section 5). Check constraints and the API refer to them.</summary>
public static class StatusIds
{
    public const byte Draft = 1;
    public const byte Submitted = 2;
    public const byte UnderReview = 3;
    public const byte ReturnedForCorrection = 4;
    public const byte Approved = 5;
    public const byte Rejected = 6;
    public const byte Waitlisted = 7;
    public const byte Enrolled = 8;
    public const byte Declined = 9;
}
