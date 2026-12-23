namespace OnlineSrs.Api.Rules;

/// <summary>US-07: the Grade 12 result must reach the program minimum. A result equal to the minimum passes.</summary>
public static class EligibilityPolicy
{
    public static bool MeetsMinimum(decimal grade12Result, decimal minGrade12Result) => grade12Result >= minGrade12Result;
}
