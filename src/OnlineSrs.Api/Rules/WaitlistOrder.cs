namespace OnlineSrs.Api.Rules;

/// <summary>BR-09: waitlisted applicants are promoted in the order in which they were waitlisted.</summary>
public static class WaitlistOrder
{
    public sealed record Candidate(int ApplicationId, DateTime WaitlistedAt);

    /// <summary>The earliest waitlisted candidate. Equal times are decided by the lower application id. Null for an empty list.</summary>
    public static Candidate? PickNext(IEnumerable<Candidate> waitlisted) =>
        waitlisted.OrderBy(c => c.WaitlistedAt).ThenBy(c => c.ApplicationId).FirstOrDefault();
}
