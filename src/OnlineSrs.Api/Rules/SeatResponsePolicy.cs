using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Rules;

/// <summary>US-10 and US-17: which actions an application offers to its applicant.</summary>
public static class SeatResponsePolicy
{
    /// <summary>Accepting or declining a seat is possible only from Approved.</summary>
    public static bool CanRespondToSeat(byte statusId) => statusId == StatusIds.Approved;

    /// <summary>The admission letter exists for Approved and Enrolled applications.</summary>
    public static bool CanDownloadAdmissionLetter(byte statusId) => statusId is StatusIds.Approved or StatusIds.Enrolled;
}
