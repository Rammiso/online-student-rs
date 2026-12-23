namespace OnlineSrs.Api.Rules;

/// <summary>Tracking numbers look like APP-2027-00123 (BR-06). The unique index is the final guard against a repeat.</summary>
public static class TrackingNumberGenerator
{
    public const string Prefix = "APP-";

    public static string Format(int year, int number) => $"{Prefix}{year:D4}-{number:D5}";

    public static string Generate(TimeProvider clock) =>
        Format(clock.GetUtcNow().Year, Random.Shared.Next(0, 100_000));

    /// <summary>Normalises what a user typed when searching.</summary>
    public static string Normalize(string input) => input.Trim().ToUpperInvariant();
}
