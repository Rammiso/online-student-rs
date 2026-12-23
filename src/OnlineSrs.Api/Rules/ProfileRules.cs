namespace OnlineSrs.Api.Rules;

/// <summary>Limits of the applicant profile. They match the check constraints of ApplicantProfile (US-03).</summary>
public static class ProfileRules
{
    public const decimal MinGrade12Result = 0m;
    public const decimal MaxGrade12Result = 700m;
    public const int MinGraduationYear = 2000;
    public const int MaxGraduationYear = 2100;

    /// <summary>Returns "Male" or "Female" in the stored spelling, or null when the value is neither.</summary>
    public static string? NormalizeGender(string? gender) => gender?.Trim().ToLowerInvariant() switch
    {
        "male" => "Male",
        "female" => "Female",
        _ => null
    };
}
