using System.ComponentModel.DataAnnotations;
using WakuwakuApp.Api.Contracts;

namespace WakuwakuApp.Tests;

public class UpdateGraphRangeRequestTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 6, 10, 0, 0, TimeSpan.Zero);

    // This covers the Validate method only. [Required] is run by ASP.NET Core, not by this test.
    private static bool IsValid(DateTimeOffset? startAt, DateTimeOffset? endAt) =>
        !new UpdateGraphRangeRequest(startAt, endAt).Validate(new ValidationContext(new object())).Any();

    [Fact]
    public void An_end_after_the_start_is_accepted() => Assert.True(IsValid(Start, Start.AddHours(1)));

    [Fact]
    public void An_end_equal_to_the_start_is_rejected() => Assert.False(IsValid(Start, Start));

    [Fact]
    public void An_end_before_the_start_is_rejected() => Assert.False(IsValid(Start, Start.AddMinutes(-1)));

    [Fact]
    public void A_range_of_exactly_24_hours_is_accepted() => Assert.True(IsValid(Start, Start.AddHours(24)));

    [Fact]
    public void A_range_over_24_hours_is_rejected() => Assert.False(IsValid(Start, Start.AddHours(24).AddMinutes(1)));

    [Fact]
    public void A_range_at_the_end_of_2099_is_accepted()
    {
        var start = new DateTimeOffset(2099, 12, 31, 23, 0, 0, TimeSpan.Zero);
        Assert.True(IsValid(start, start.AddMinutes(59)));
    }

    [Fact]
    public void A_range_that_reaches_2100_is_rejected()
    {
        var start = new DateTimeOffset(2099, 12, 31, 23, 0, 0, TimeSpan.Zero);
        Assert.False(IsValid(start, start.AddHours(1)));
    }

    // This value used to be saved and then made /api/stats fail with 500.
    [Fact]
    public void A_range_at_the_end_of_year_9999_is_rejected()
    {
        var end = new DateTimeOffset(9999, 12, 31, 23, 59, 0, TimeSpan.Zero);
        Assert.False(IsValid(end.AddHours(-1), end));
    }

    [Fact]
    public void A_range_before_2000_is_rejected()
    {
        var start = new DateTimeOffset(1999, 12, 31, 23, 0, 0, TimeSpan.Zero);
        Assert.False(IsValid(start, start.AddMinutes(30)));
    }

    // The limits are in UTC, so a Japanese time just after midnight on 1 January 2000 is still in 1999.
    [Fact]
    public void The_limits_are_checked_in_utc()
    {
        var start = new DateTimeOffset(2000, 1, 1, 0, 30, 0, TimeSpan.FromHours(9));
        Assert.False(IsValid(start, start.AddHours(1)));
    }

    [Fact]
    public void A_missing_end_does_not_fail_the_comparison() =>
        Assert.Empty(new UpdateGraphRangeRequest(Start, null).Validate(new ValidationContext(new object())));
}
