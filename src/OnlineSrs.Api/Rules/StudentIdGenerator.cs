namespace OnlineSrs.Api.Rules;

/// <summary>Student ids look like STU-2027-004217 (BR-06). The unique index on Enrollment.StudentId is the final guard.</summary>
public static class StudentIdGenerator
{
    public const string Prefix = "STU-";

    public static string Format(int year, int number) => $"{Prefix}{year:D4}-{number:D6}";

    public static string Generate(TimeProvider clock) =>
        Format(clock.GetUtcNow().Year, Random.Shared.Next(0, 1_000_000));
}
