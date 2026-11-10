using System.ComponentModel.DataAnnotations;
using WakuwakuApp.Api.Contracts;

namespace WakuwakuApp.Tests;

public class StatsQueryTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 10, 13, 0, 0, TimeSpan.Zero);

    private static bool IsValid(DateTimeOffset? from, DateTimeOffset? to) =>
        !new StatsQuery(from, to).Validate(new ValidationContext(new object())).Any();

    [Fact]
    public void No_range_is_accepted() => Assert.True(IsValid(null, null));

    [Fact]
    public void A_range_of_two_hours_is_accepted() => Assert.True(IsValid(Start, Start.AddHours(2)));

    [Fact]
    public void Only_a_start_is_rejected() => Assert.False(IsValid(Start, null));

    [Fact]
    public void Only_an_end_is_rejected() => Assert.False(IsValid(null, Start));

    [Fact]
    public void An_end_before_the_start_is_rejected() => Assert.False(IsValid(Start, Start.AddMinutes(-1)));

    [Fact]
    public void A_range_of_exactly_24_hours_is_accepted() => Assert.True(IsValid(Start, Start.AddHours(24)));

    [Fact]
    public void A_range_over_24_hours_is_rejected() => Assert.False(IsValid(Start, Start.AddHours(24).AddMinutes(1)));

    [Fact]
    public void A_range_at_the_end_of_year_9999_is_rejected()
    {
        var end = new DateTimeOffset(9999, 12, 31, 23, 59, 0, TimeSpan.Zero);
        Assert.False(IsValid(end.AddHours(-1), end));
    }
}
