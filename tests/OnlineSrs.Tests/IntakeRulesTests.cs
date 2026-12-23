using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Rules;
using OnlineSrs.Api.Validators;

namespace OnlineSrs.Tests;

public class IntakePolicyTests
{
    [Fact]
    public void Deadline_must_be_strictly_before_the_start_date()
    {
        var start = new DateOnly(2027, 9, 1);
        Assert.True(IntakePolicy.IsDeadlineBeforeStart(start.AddDays(-1), start));
        Assert.False(IntakePolicy.IsDeadlineBeforeStart(start, start));
        Assert.False(IntakePolicy.IsDeadlineBeforeStart(start.AddDays(1), start));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-5, false)]
    [InlineData(1, true)]
    [InlineData(32767, true)]
    [InlineData(32768, false)]
    public void Capacity_is_above_0_and_fits_a_smallint(int capacity, bool valid) =>
        Assert.Equal(valid, IntakePolicy.IsValidCapacity(capacity));

    [Theory]
    [InlineData("2027/2028", true)]
    [InlineData("2027-2028", false)]
    [InlineData("27/28", false)]
    [InlineData("2027/20288", false)]
    [InlineData("abcd/efgh", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Academic_year_must_look_like_YYYY_slash_YYYY(string? year, bool valid) =>
        Assert.Equal(valid, IntakePolicy.IsValidAcademicYear(year));

    [Fact]
    public void Capacity_cannot_drop_below_the_seats_used()
    {
        Assert.True(IntakePolicy.CanSetCapacity(10, 10));
        Assert.True(IntakePolicy.CanSetCapacity(11, 10));
        Assert.False(IntakePolicy.CanSetCapacity(9, 10));
    }

    [Fact]
    public void The_validator_reports_the_deadline_error_on_the_deadline_field()
    {
        var result = new IntakeCreateRequestValidator().Validate(
            new IntakeCreateRequest(1, "2027/2028", new DateOnly(2027, 9, 1), new DateOnly(2027, 10, 1), 30));

        var error = Assert.Single(result.Errors);
        Assert.Equal("ApplicationDeadline", error.PropertyName);
        Assert.Equal("The application deadline must be before the start date.", error.ErrorMessage);
    }

    [Fact]
    public void A_valid_intake_passes()
    {
        Assert.True(new IntakeCreateRequestValidator().Validate(
            new IntakeCreateRequest(1, "2027/2028", new DateOnly(2027, 9, 1), new DateOnly(2027, 8, 1), 30)).IsValid);
        Assert.True(new IntakeUpdateRequestValidator().Validate(
            new IntakeUpdateRequest("2027/2028", new DateOnly(2027, 9, 1), new DateOnly(2027, 8, 1), 30)).IsValid);
    }

    [Fact]
    public void Missing_fields_are_reported_per_field()
    {
        var names = new IntakeCreateRequestValidator().Validate(new IntakeCreateRequest(null, null, null, null, null))
            .Errors.Select(e => e.PropertyName).ToHashSet();

        Assert.Equal(new[] { "ProgramId", "AcademicYear", "StartDate", "ApplicationDeadline", "Capacity" }.ToHashSet(), names);
    }
}

public class IntakeAvailabilityTests
{
    private static readonly DateOnly Deadline = new(2027, 8, 1);

    [Fact]
    public void The_deadline_day_is_still_open() => Assert.True(IntakeAvailability.IsOpen(Deadline, Deadline));

    [Fact]
    public void The_day_before_is_open() => Assert.True(IntakeAvailability.IsOpen(Deadline, Deadline.AddDays(-1)));

    [Fact]
    public void The_day_after_is_closed() => Assert.False(IntakeAvailability.IsOpen(Deadline, Deadline.AddDays(1)));

    [Theory]
    [InlineData(30, 0, 30)]
    [InlineData(30, 12, 18)]
    [InlineData(30, 30, 0)]
    [InlineData(30, 31, 0)] // never negative
    public void Seats_left_is_capacity_minus_seats_used(int capacity, int used, int expected) =>
        Assert.Equal(expected, IntakeAvailability.SeatsLeft(capacity, used));
}
