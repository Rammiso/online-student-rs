namespace OnlineSrs.Api.Rules;

/// <summary>BR-03: Approved plus Enrolled applicants can never exceed the capacity of the intake.</summary>
public static class SeatCapacity
{
    /// <summary>True while at least one seat is free: seats used is below the capacity.</summary>
    public static bool CanApprove(int capacity, int seatsUsed) => seatsUsed < capacity;
}
