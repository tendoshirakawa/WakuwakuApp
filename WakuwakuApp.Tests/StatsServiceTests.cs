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
        DateTime? now = null,
        params Segment[] segments)
    {
        var setting = new EventSetting { GraphStartAt = startAt, GraphEndAt = endAt };
        return new StatsService(
            clicks,
            new FakeEventSettingRepository(setting),
            new FakeSegmentRepository(segments),
            new FakeTimeProvider(now ?? Utc(12, 0)));
    }

    private static Segment Session(int id, DateTime? startedAt, DateTime? endedAt) =>
        new() { Id = id, Name = $"Session {id}", Color = "#000000", StartedAt = startedAt, EndedAt = endedAt };

    private static StatsService CreateServiceWithViewers(int? viewerCount, params MinuteOffsetCount[] counts)
    {
        var setting = new EventSetting
        {
            GraphStartAt = Utc(10, 0),
            GraphEndAt = Utc(10, 4),
            ViewerCount = viewerCount
        };
        return new StatsService(
            new FakeClickRepository(counts),
            new FakeEventSettingRepository(setting),
            new FakeSegmentRepository(),
            new FakeTimeProvider(Utc(12, 0)));
    }

    [Fact]
    public async Task Clicks_per_viewer_is_the_total_for_the_range_divided_by_the_viewers()
    {
        var service = CreateServiceWithViewers(4, new MinuteOffsetCount(0, 5), new MinuteOffsetCount(2, 5));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(2.5, stats.ClicksPerViewer);
        Assert.Equal(10, stats.Minutes[^1].Cumulative);
    }

    [Fact]
    public async Task Changing_the_viewers_works_out_the_clicks_per_viewer_again()
    {
        var setting = new EventSetting { GraphStartAt = Utc(10, 0), GraphEndAt = Utc(10, 4), ViewerCount = 4 };
        var settings = new FakeEventSettingRepository(setting);
        var service = new StatsService(
            new FakeClickRepository(new MinuteOffsetCount(0, 10)),
            settings,
            new FakeSegmentRepository(),
            new FakeTimeProvider(Utc(12, 0)));

        var before = await service.GetAsync(CancellationToken.None);
        await settings.SaveViewerCountAsync(10, CancellationToken.None);
        var after = await service.GetAsync(CancellationToken.None);

        Assert.Equal(2.5, before.ClicksPerViewer);
        Assert.Equal(1, after.ClicksPerViewer);
    }

    [Fact]
    public async Task Clicks_per_viewer_is_null_when_the_viewers_are_not_set()
    {
        var service = CreateServiceWithViewers(null, new MinuteOffsetCount(0, 5));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Null(stats.ClicksPerViewer);
    }

    [Fact]
    public async Task Clicks_per_viewer_is_null_instead_of_dividing_by_zero()
    {
        var service = CreateServiceWithViewers(0, new MinuteOffsetCount(0, 5));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Null(stats.ClicksPerViewer);
    }

    [Fact]
    public async Task Each_minute_belongs_to_the_session_that_covers_it()
    {
        var service = CreateService(
            new FakeClickRepository(),
            Utc(10, 0),
            Utc(10, 5),
            null,
            Session(1, Utc(10, 1), Utc(10, 2)),
            Session(2, Utc(10, 2), Utc(10, 4)));

        var stats = await service.GetAsync(CancellationToken.None);

        // The end of a session is not included, so 10:02 belongs only to session 2.
        Assert.Equal([null, 1, 2, 2, null], stats.Minutes.Select(m => m.SegmentId));
    }

    [Fact]
    public async Task A_session_wider_than_the_range_covers_only_the_minutes_shown()
    {
        var service = CreateService(
            new FakeClickRepository(),
            Utc(10, 0),
            Utc(10, 2),
            null,
            Session(1, Utc(9, 0), Utc(11, 0)));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal([1, 1], stats.Minutes.Select(m => m.SegmentId));
    }

    [Fact]
    public async Task A_session_with_no_end_lasts_until_the_next_session_starts()
    {
        var service = CreateService(
            new FakeClickRepository(),
            Utc(10, 0),
            Utc(10, 5),
            null,
            Session(2, Utc(10, 3), Utc(10, 4)),
            Session(1, Utc(10, 1), null));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal([null, 1, 1, 2, null], stats.Minutes.Select(m => m.SegmentId));
    }

    [Fact]
    public async Task Two_sessions_with_no_end_follow_each_other()
    {
        var service = CreateService(
            new FakeClickRepository(),
            Utc(10, 0),
            Utc(10, 4),
            null,
            Session(1, Utc(10, 1), null),
            Session(2, Utc(10, 3), null));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal([null, 1, 1, 2], stats.Minutes.Select(m => m.SegmentId));
    }

    [Fact]
    public async Task The_last_session_with_no_end_lasts_to_the_end_of_the_graph()
    {
        var service = CreateService(
            new FakeClickRepository(),
            Utc(10, 0),
            Utc(10, 4),
            null,
            Session(1, Utc(10, 1), Utc(10, 2)),
            Session(2, Utc(10, 2), null));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal([null, 1, 2, 2], stats.Minutes.Select(m => m.SegmentId));
    }

    [Fact]
    public async Task A_session_with_no_times_covers_no_minutes()
    {
        var service = CreateService(new FakeClickRepository(), Utc(10, 0), Utc(10, 2), null, Session(1, null, null));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.All(stats.Minutes, minute => Assert.Null(minute.SegmentId));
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
    public async Task Without_a_set_range_an_hour_either_side_of_now_is_shown()
    {
        var service = CreateService(new FakeClickRepository(), null, null, Utc(12, 30, 45));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Utc(11, 30), stats.From);
        Assert.Equal(Utc(13, 30), stats.To);
        Assert.Equal(120, stats.Minutes.Count);
        // The current minute is inside the range, so a click made now appears on the graph.
        Assert.Contains(stats.Minutes, m => m.Minute == Utc(12, 30));
    }

    [Fact]
    public async Task A_range_with_only_one_time_counts_as_not_set()
    {
        var service = CreateService(new FakeClickRepository(), Utc(10, 0), null, Utc(12, 0));

        var stats = await service.GetAsync(CancellationToken.None);

        Assert.Equal(Utc(11, 0), stats.From);
    }

    [Fact]
    public async Task A_given_range_is_used_instead_of_the_saved_one()
    {
        var clicks = new FakeClickRepository();
        var service = CreateService(clicks, Utc(8, 0), Utc(9, 0));

        var stats = await service.GetAsync(Utc(10, 0, 30), Utc(10, 2, 15), CancellationToken.None);

        Assert.Equal(Utc(10, 0), stats.From);
        Assert.Equal(Utc(10, 3), stats.To);
        Assert.Equal(Utc(10, 0), clicks.RequestedFrom);
        Assert.Equal(Utc(10, 3), clicks.RequestedTo);
    }

    [Fact]
    public async Task A_given_range_still_uses_the_saved_viewer_count()
    {
        var service = CreateServiceWithViewers(4, new MinuteOffsetCount(0, 8));

        var stats = await service.GetAsync(Utc(10, 0), Utc(10, 1), CancellationToken.None);

        Assert.Equal(2, stats.ClicksPerViewer);
    }
}
