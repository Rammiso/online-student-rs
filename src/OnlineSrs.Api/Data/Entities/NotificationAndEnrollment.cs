namespace OnlineSrs.Api.Data.Entities;

public class Notification
{
    public int NotificationId { get; set; }
    public int HistoryId { get; set; }
    public string Message { get; set; } = null!;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public string EmailStatus { get; set; } = "Pending";
    public DateTime? EmailSentAt { get; set; }
    public string? EmailError { get; set; }

    public ApplicationStatusHistory History { get; set; } = null!;
}

public class Enrollment
{
    public int EnrollmentId { get; set; }
    public int ApplicationId { get; set; }
    public string StudentId { get; set; } = null!;
    public DateTime EnrolledAt { get; set; }

    public Application Application { get; set; } = null!;
}
