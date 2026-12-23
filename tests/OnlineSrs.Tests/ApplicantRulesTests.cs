using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Rules;
using OnlineSrs.Api.Validators;

namespace OnlineSrs.Tests;

public class ProfileValidatorTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly TimeProvider Clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));

    private static readonly ProfileRequest Valid =
        new(new DateOnly(2007, 3, 14), "Female", "+251911000000", 5, "Bole Preparatory School", 2025, 540.5m);

    private static ProfileRequestValidator Validator => new(Clock);

    [Theory]
    [InlineData("0", true)]
    [InlineData("700", true)]
    [InlineData("-0.01", false)]
    [InlineData("700.01", false)]
    [InlineData("540.555", false)] // more than 2 decimals would be rounded by the database
    public void Grade_12_result_must_be_between_0_and_700(string value, bool valid) =>
        Assert.Equal(valid, Validator.Validate(Valid with { Grade12Result = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture) }).IsValid);

    [Fact]
    public void A_complete_profile_is_valid() => Assert.True(Validator.Validate(Valid).IsValid);

    [Fact]
    public void An_invalid_grade_is_reported_on_its_field()
    {
        var error = Assert.Single(Validator.Validate(Valid with { Grade12Result = 701 }).Errors);
        Assert.Equal("Grade12Result", error.PropertyName);
        Assert.Equal("Grade 12 result must be between 0 and 700.", error.ErrorMessage);
    }

    [Fact]
    public void Every_required_field_is_reported_when_empty()
    {
        var names = Validator.Validate(new ProfileRequest(null, null, null, null, null, null, null))
            .Errors.Select(e => e.PropertyName).ToHashSet();

        Assert.Equal(new[] { "DateOfBirth", "Gender", "Phone", "ZoneId", "PreviousSchool", "GraduationYear", "Grade12Result" }.ToHashSet(), names);
    }

    [Theory]
    [InlineData("2026-12-22", true)] // today
    [InlineData("2026-12-23", false)]
    public void Date_of_birth_cannot_be_in_the_future(string date, bool valid) =>
        Assert.Equal(valid, Validator.Validate(Valid with { DateOfBirth = DateOnly.Parse(date) }).IsValid);

    [Theory]
    [InlineData(2000, true)]
    [InlineData(2100, true)]
    [InlineData(1999, false)]
    [InlineData(2101, false)]
    public void Graduation_year_is_between_2000_and_2100(int year, bool valid) =>
        Assert.Equal(valid, Validator.Validate(Valid with { GraduationYear = year }).IsValid);

    [Theory]
    [InlineData("male", "Male")]
    [InlineData(" FEMALE ", "Female")]
    [InlineData("other", null)]
    public void Gender_is_stored_as_Male_or_Female(string input, string? expected) =>
        Assert.Equal(expected, ProfileRules.NormalizeGender(input));
}

public class ApplicationRulesTests
{
    [Theory]
    [InlineData(2027, 123, "APP-2027-00123")]
    [InlineData(2027, 0, "APP-2027-00000")]
    [InlineData(2030, 99999, "APP-2030-99999")]
    public void Tracking_number_format(int year, int number, string expected) =>
        Assert.Equal(expected, TrackingNumberGenerator.Format(year, number));

    [Fact]
    public void Generated_numbers_match_the_format_and_the_database_limits()
    {
        for (var i = 0; i < 200; i++)
        {
            var number = TrackingNumberGenerator.Generate(TimeProvider.System);
            Assert.Matches(@"^APP-\d{4}-\d{5}$", number);
            Assert.True(number.Length <= 20); // TrackingNumber is NVARCHAR(20)
        }
    }

    [Fact]
    public void Search_input_is_trimmed_and_upper_cased() =>
        Assert.Equal("APP-2027-00123", TrackingNumberGenerator.Normalize("  app-2027-00123 "));

    [Theory]
    [InlineData(StatusIds.Draft, true)]
    [InlineData(StatusIds.Submitted, true)]
    [InlineData(StatusIds.UnderReview, true)]
    [InlineData(StatusIds.ReturnedForCorrection, true)]
    [InlineData(StatusIds.Approved, true)]
    [InlineData(StatusIds.Waitlisted, true)]
    [InlineData(StatusIds.Enrolled, true)]
    [InlineData(StatusIds.Rejected, false)]
    [InlineData(StatusIds.Declined, false)]
    public void Only_rejected_and_declined_applications_stop_being_active(byte statusId, bool active) =>
        Assert.Equal(active, ActiveApplication.IsActive(statusId));
}
