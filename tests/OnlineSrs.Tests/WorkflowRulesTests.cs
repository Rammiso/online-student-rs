using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Tests;

public class TransitionRulesTests
{
    private static readonly byte[] AllStatuses = Enumerable.Range(1, 9).Select(i => (byte)i).ToArray();

    public static IEnumerable<object[]> AllowedPairs() =>
        TransitionRules.Allowed.Select(p => new object[] { p.From, p.To });

    public static IEnumerable<object[]> RefusedPairs() =>
        from f in AllStatuses
        from t in AllStatuses
        where !TransitionRules.Allowed.Contains((f, t))
        select new object[] { f, t };

    [Theory]
    [MemberData(nameof(AllowedPairs))]
    public void Listed_moves_are_allowed(byte from, byte to) => Assert.True(TransitionRules.IsAllowed(from, to));

    [Theory]
    [MemberData(nameof(RefusedPairs))]
    public void Every_other_move_is_refused(byte from, byte to) => Assert.False(TransitionRules.IsAllowed(from, to));

    [Fact]
    public void There_are_exactly_ten_allowed_moves_and_71_refused() =>
        Assert.Equal((10, 71), (TransitionRules.Allowed.Count, RefusedPairs().Count()));

    [Theory]
    [InlineData(StatusIds.Rejected)]
    [InlineData(StatusIds.Enrolled)]
    [InlineData(StatusIds.Declined)]
    public void Final_statuses_have_no_way_out(byte status)
    {
        Assert.True(TransitionRules.IsFinal(status));
        Assert.DoesNotContain(TransitionRules.Allowed, p => p.From == status);
    }

    [Theory]
    [InlineData(StatusIds.Draft)]
    [InlineData(StatusIds.Submitted)]
    [InlineData(StatusIds.UnderReview)]
    [InlineData(StatusIds.ReturnedForCorrection)]
    [InlineData(StatusIds.Approved)]
    [InlineData(StatusIds.Waitlisted)]
    public void Other_statuses_are_not_final(byte status) => Assert.False(TransitionRules.IsFinal(status));

    [Theory]
    [InlineData(StatusIds.ReturnedForCorrection, true)]
    [InlineData(StatusIds.Rejected, true)]
    [InlineData(StatusIds.Approved, false)]
    [InlineData(StatusIds.Waitlisted, false)]
    [InlineData(StatusIds.Submitted, false)]
    public void Only_return_and_reject_need_a_note(byte to, bool required) =>
        Assert.Equal(required, TransitionRules.RequiresNote(to));

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Photo is blurry", true)]
    public void A_blank_note_does_not_count(string? note, bool ok) => Assert.Equal(ok, TransitionRules.HasNote(note));

    [Fact]
    public void The_rules_match_the_StatusTransition_seed_data()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=none;Database=none").Options);
        var seeded = Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>(db).Model.FindEntityType(typeof(StatusTransition))!.GetSeedData()
            .Select(d => ((byte)d["FromStatusId"]!, (byte)d["ToStatusId"]!)).ToHashSet();

        Assert.True(seeded.SetEquals(TransitionRules.Allowed));
    }
}

public class EligibilityPolicyTests
{
    [Theory]
    [InlineData("450", "450", true)]    // equal to the minimum passes
    [InlineData("450.01", "450", true)]
    [InlineData("449.99", "450", false)]
    [InlineData("0", "0", true)]
    public void Boundary(string grade, string minimum, bool expected) =>
        Assert.Equal(expected, EligibilityPolicy.MeetsMinimum(
            decimal.Parse(grade, System.Globalization.CultureInfo.InvariantCulture),
            decimal.Parse(minimum, System.Globalization.CultureInfo.InvariantCulture)));
}

public class DeadlinePolicyTests
{
    private static readonly DateOnly Deadline = new(2027, 8, 1);

    [Fact]
    public void A_draft_can_be_submitted_on_the_deadline_day() =>
        Assert.True(DeadlinePolicy.CanSubmit(StatusIds.Draft, Deadline, Deadline));

    [Fact]
    public void A_draft_cannot_be_submitted_the_day_after() =>
        Assert.False(DeadlinePolicy.CanSubmit(StatusIds.Draft, Deadline, Deadline.AddDays(1)));

    [Fact]
    public void A_returned_application_can_be_resubmitted_after_the_deadline() =>
        Assert.True(DeadlinePolicy.CanSubmit(StatusIds.ReturnedForCorrection, Deadline, Deadline.AddDays(90)));

    [Fact]
    public void A_new_application_cannot_be_started_after_the_deadline()
    {
        Assert.True(DeadlinePolicy.CanStart(Deadline, Deadline));
        Assert.False(DeadlinePolicy.CanStart(Deadline, Deadline.AddDays(1)));
    }
}

public class SeatCapacityTests
{
    [Theory]
    [InlineData(30, 0, true)]
    [InlineData(30, 29, true)]  // one seat left
    [InlineData(30, 30, false)] // at capacity
    [InlineData(30, 31, false)] // over capacity
    public void CanApprove_only_while_a_seat_is_free(int capacity, int used, bool expected) =>
        Assert.Equal(expected, SeatCapacity.CanApprove(capacity, used));
}

public class EditableStatusPolicyTests
{
    [Theory]
    [InlineData(StatusIds.Draft, true)]
    [InlineData(StatusIds.ReturnedForCorrection, true)]
    [InlineData(StatusIds.Submitted, false)]
    [InlineData(StatusIds.UnderReview, false)]
    [InlineData(StatusIds.Approved, false)]
    [InlineData(StatusIds.Rejected, false)]
    [InlineData(StatusIds.Waitlisted, false)]
    [InlineData(StatusIds.Enrolled, false)]
    [InlineData(StatusIds.Declined, false)]
    public void Only_draft_and_returned_can_be_changed(byte status, bool editable) =>
        Assert.Equal(editable, EditableStatusPolicy.CanEdit(status));
}
