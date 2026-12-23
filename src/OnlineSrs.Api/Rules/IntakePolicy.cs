using System.Text.RegularExpressions;

namespace OnlineSrs.Api.Rules;

/// <summary>Rules for saving an intake (US-19, BR-03). They mirror the check constraints of the Intake table.</summary>
public static partial class IntakePolicy
{
    public const int MaxCapacity = short.MaxValue; // Intake.Capacity is a SMALLINT

    [GeneratedRegex(@"^\d{4}/\d{4}$")]
    private static partial Regex AcademicYearPattern();

    public static bool IsValidAcademicYear(string? academicYear) =>
        academicYear is not null && AcademicYearPattern().IsMatch(academicYear);

    /// <summary>The deadline must be earlier than the start date (US-19).</summary>
    public static bool IsDeadlineBeforeStart(DateOnly deadline, DateOnly start) => deadline < start;

    public static bool IsValidCapacity(int capacity) => capacity is > 0 and <= MaxCapacity;

    /// <summary>Capacity can never go below the number of Approved and Enrolled applicants (BR-03).</summary>
    public static bool CanSetCapacity(int newCapacity, int seatsUsed) => newCapacity >= seatsUsed;
}
