namespace OnlineSrs.Api.Rules;

/// <summary>
/// Values that Deliverable 2 (section 2.5) says are never stored: whether an intake is open and how many seats are left.
/// </summary>
public static class IntakeAvailability
{
    /// <summary>
    /// An intake is open while today is on or before the application deadline: the deadline is the
    /// last day for starting and submitting (BR-02).
    /// </summary>
    public static bool IsOpen(DateOnly applicationDeadline, DateOnly today) => today <= applicationDeadline;

    /// <summary>Capacity minus the Approved and Enrolled applications. Never below 0.</summary>
    public static int SeatsLeft(int capacity, int seatsUsed) => Math.Max(0, capacity - seatsUsed);

    public static DateOnly TodayUtc(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
}
