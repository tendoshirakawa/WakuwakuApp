using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

public class StatsServiceTests
{
    private static DateTime Utc(int hour, int minute, int second = 0) =>
        new(2026, 11, 6, hour, minute, second, DateTimeKind.Utc);

    private static StatsService CreateService(
        FakeClickRepository clicks,
        DateTime? startAt,
        DateTime? endAt,
        DateTime? now = null)
    {
        var setting = new EventSetting { GraphStartAt = startAt, GraphEndAt = endAt };
        return new StatsService(
            clicks,
            new FakeEventSettingRepository(setting),
            new FakeTimeProvider(now ?? Utc(12, 0)));
    }

    [Fact]
    public async Task Minutes_with_no_clicks_are_filled_with_zero()
    {
        var clicks = new FakeClickRepository(new MinuteOffsetCount(0, 5), new MinuteOffsetCount(2, 7));
        var service = CreateService(clicks, Utc(10, 0), Utc(10, 4));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal([5, 0, 7, 0], stats.Minutes.Select(m => m.Count));
        Assert.Equal(Utc(10, 2), stats.Minutes[2].Minute);
    }

    [Fact]
    public async Task Cumulative_is_the_running_total_of_the_counts()
    {
        // The SQL has no ORDER BY, so the counts are passed out of order here.
        var clicks = new FakeClickRepository(new MinuteOffsetCount(2, 7), new MinuteOffsetCount(0, 5));
        var service = CreateService(clicks, Utc(10, 0), Utc(10, 4));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal([5, 5, 12, 12], stats.Minutes.Select(m => m.Cumulative));
    }

    [Fact]
    public async Task A_set_range_is_widened_to_whole_minutes()
    {
        var clicks = new FakeClickRepository();
        var service = CreateService(clicks, Utc(10, 0, 30), Utc(10, 2, 15));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Utc(10, 0), stats.From);
        Assert.Equal(Utc(10, 3), stats.To);
        Assert.Equal(3, stats.Minutes.Count);
        // 学習メモ: Assert.Equal は DateTime の Kind を比べない。JSON の Z に関わるので、別に確かめている。
        Assert.Equal(DateTimeKind.Utc, stats.From.Kind);
        Assert.Equal(DateTimeKind.Utc, stats.Minutes[0].Minute.Kind);
        Assert.Equal(Utc(10, 0), clicks.RequestedFrom);
        Assert.Equal(Utc(10, 3), clicks.RequestedTo);
    }

    [Fact]
    public async Task An_end_time_on_a_whole_minute_is_not_moved()
    {
        var service = CreateService(new FakeClickRepository(), Utc(10, 0), Utc(10, 2));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Utc(10, 2), stats.To);
        Assert.Equal(2, stats.Minutes.Count);
    }

    [Fact]
    public async Task Without_a_set_range_the_last_two_hours_are_shown()
    {
        var service = CreateService(new FakeClickRepository(), null, null, Utc(12, 30, 45));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Utc(10, 31), stats.From);
        Assert.Equal(Utc(12, 31), stats.To);
        Assert.Equal(120, stats.Minutes.Count);
    }

    [Fact]
    public async Task A_range_with_only_one_time_counts_as_not_set()
    {
        var service = CreateService(new FakeClickRepository(), Utc(10, 0), null, Utc(12, 0));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Utc(10, 1), stats.From);
    }
}
