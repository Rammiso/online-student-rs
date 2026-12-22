using OnlineSrs.Api.Data.Entities;

namespace OnlineSrs.Api.Rules;

/// <summary>
/// The status workflow of BR-07. The database table StatusTransition is what the service reads at run time;
/// this class holds the same ten pairs so the rules can be unit-tested and compared with the seed data.
/// </summary>
public static class TransitionRules
{
    public static readonly IReadOnlySet<(byte From, byte To)> Allowed = new HashSet<(byte, byte)>
    {
        (StatusIds.Draft, StatusIds.Submitted),
        (StatusIds.Submitted, StatusIds.UnderReview),
        (StatusIds.UnderReview, StatusIds.Approved),
        (StatusIds.UnderReview, StatusIds.Rejected),
        (StatusIds.UnderReview, StatusIds.Waitlisted),
        (StatusIds.UnderReview, StatusIds.ReturnedForCorrection),
        (StatusIds.ReturnedForCorrection, StatusIds.Submitted),
        (StatusIds.Waitlisted, StatusIds.Approved),
        (StatusIds.Approved, StatusIds.Enrolled),
        (StatusIds.Approved, StatusIds.Declined)
    };

    public static bool IsAllowed(byte from, byte to) => Allowed.Contains((from, to));

    /// <summary>Statuses that cannot change any more (Rejected, Enrolled, Declined).</summary>
    public static bool IsFinal(byte statusId) => statusId is StatusIds.Rejected or StatusIds.Enrolled or StatusIds.Declined;

    /// <summary>BR-08: a move to Returned for Correction or Rejected needs a written note.</summary>
    public static bool RequiresNote(byte toStatusId) => toStatusId is StatusIds.ReturnedForCorrection or StatusIds.Rejected;

    public static bool HasNote(string? note) => !string.IsNullOrWhiteSpace(note);
}
