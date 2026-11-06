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
    public void A_missing_end_does_not_fail_the_comparison() =>
        Assert.Empty(new UpdateGraphRangeRequest(Start, null).Validate(new ValidationContext(new object())));
}
