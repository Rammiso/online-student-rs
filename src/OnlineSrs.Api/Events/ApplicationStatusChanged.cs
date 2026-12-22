namespace OnlineSrs.Api.Events;

/// <summary>Raised by the workflow service when an application moves to a new status (US-11).</summary>
public sealed record ApplicationStatusChanged(
    int ApplicationId,
    string TrackingNumber,
    int ApplicantId,
    byte? FromStatusId,
    byte ToStatusId,
    string ToStatusName,
    int? ChangedBy,
    string? Note);
