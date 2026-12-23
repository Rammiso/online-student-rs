using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Rules;

/// <summary>BR-02: a new application is started and a draft is submitted only up to the deadline. A returned application can be resubmitted after it.</summary>
public static class DeadlinePolicy
{
    public static bool CanStart(DateOnly deadline, DateOnly today) => IntakeAvailability.IsOpen(deadline, today);

    public static bool CanSubmit(byte currentStatusId, DateOnly deadline, DateOnly today) =>
        currentStatusId == StatusIds.ReturnedForCorrection || IntakeAvailability.IsOpen(deadline, today);
}
