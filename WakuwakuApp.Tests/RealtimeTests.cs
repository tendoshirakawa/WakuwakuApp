using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Realtime;
using WakuwakuApp.Api.Repositories;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

public class RealtimeTests
{
    private static readonly DateTime Now = new(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc);

    private static ClickChangeBroadcaster CreateBroadcaster(
        IClickChangeTracker tracker,
        IGraphNotifier notifier,
        long totalClicks = 0,
        FakeClickRepository? clicks = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IClickRepository>(clicks ?? new FakeClickRepository { TotalClicks = totalClicks });
        services.AddOptions<BalloonOptions>();
        services.AddScoped<IBalloonService, BalloonService>();

        return new ClickChangeBroadcaster(
            tracker,
            notifier,
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ClickChangeBroadcaster>.Instance);
    }

    [Fact]
    public async Task The_message_carries_the_balloon()
    {
        var tracker = new ClickChangeTracker();
        var notifier = new FakeGraphNotifier();
        var broadcaster = CreateBroadcaster(tracker, notifier, totalClicks: 250);
        tracker.MarkChanged();

        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);

        Assert.Equal(new BalloonState(250, 100, 2, 50), notifier.LastBalloon);
    }

    [Fact]
    public void Changes_can_be_taken_only_once()
    {
        var tracker = new ClickChangeTracker();
        tracker.MarkChanged();
        tracker.MarkChanged();

        Assert.True(tracker.TakeChanges());
        Assert.False(tracker.TakeChanges());
    }

    [Fact]
    public async Task A_saved_click_is_marked_as_a_change()
    {
        var clicks = new FakeClickRepository();
        var tracker = new ClickChangeTracker();
        var service = new ClickService(clicks, tracker, new FakeTimeProvider(Now));

        await service.RecordAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(Now, clicks.SavedClick!.ClickedAt);
        Assert.True(tracker.TakeChanges());
    }

    [Fact]
    public async Task A_click_that_was_not_saved_is_not_marked()
    {
        var clicks = new FakeClickRepository { SaveError = new InvalidOperationException() };
        var tracker = new ClickChangeTracker();
        var service = new ClickService(clicks, tracker, new FakeTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RecordAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.False(tracker.TakeChanges());
    }

    [Fact]
    public async Task Many_clicks_between_ticks_send_one_message()
    {
        var tracker = new ClickChangeTracker();
        var notifier = new FakeGraphNotifier();
        var broadcaster = CreateBroadcaster(tracker, notifier);

        for (var i = 0; i < 300; i++)
        {
            tracker.MarkChanged();
        }

        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);
        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);

        Assert.Equal(1, notifier.ClicksChangedCount);
    }

    [Fact]
    public async Task A_failed_message_is_sent_again_on_the_next_tick()
    {
        var tracker = new ClickChangeTracker();
        var notifier = new FakeGraphNotifier { SendError = new InvalidOperationException() };
        var broadcaster = CreateBroadcaster(tracker, notifier);
        tracker.MarkChanged();

        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);
        notifier.SendError = null;
        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);

        Assert.Equal(1, notifier.ClicksChangedCount);
    }

    // For example, the database is not reachable for a moment. The broadcaster must keep running and try again.
    [Fact]
    public async Task A_failed_database_read_is_tried_again_on_the_next_tick()
    {
        var tracker = new ClickChangeTracker();
        var notifier = new FakeGraphNotifier();
        var clicks = new FakeClickRepository { TotalClicks = 5, CountError = new InvalidOperationException() };
        var broadcaster = CreateBroadcaster(tracker, notifier, clicks: clicks);
        tracker.MarkChanged();

        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);
        var countAfterFailure = notifier.ClicksChangedCount;
        clicks.CountError = null;
        await broadcaster.BroadcastIfChangedAsync(CancellationToken.None);

        Assert.Equal(0, countAfterFailure);
        Assert.Equal(5, notifier.LastBalloon?.TotalClicks);
    }

    [Fact]
    public async Task Open_pages_are_not_told_when_saving_settings_fails()
    {
        var notifier = new FakeGraphNotifier();
        var repository = new FakeEventSettingRepository(new EventSetting()) { SaveError = new InvalidOperationException() };
        var service = new SettingsService(repository, notifier);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SaveViewerCountAsync(10, CancellationToken.None));

        Assert.Equal(0, notifier.SettingsChangedCount);
    }

    [Fact]
    public async Task Saving_settings_tells_open_pages()
    {
        var notifier = new FakeGraphNotifier();
        var service = new SettingsService(new FakeEventSettingRepository(new EventSetting()), notifier);

        await service.SaveViewerCountAsync(10, CancellationToken.None);

        Assert.Equal(1, notifier.SettingsChangedCount);
        Assert.Empty(notifier.SentRanges);
    }

    // The range goes in the message, and saving the same range again sends it again,
    // so that a page opened later can be brought to the same range.
    [Fact]
    public async Task Saving_a_range_sends_it_every_time()
    {
        var notifier = new FakeGraphNotifier();
        var service = new SettingsService(new FakeEventSettingRepository(new EventSetting()), notifier);

        await service.SaveGraphRangeAsync(Now, Now.AddHours(1), CancellationToken.None);
        await service.SaveGraphRangeAsync(Now, Now.AddHours(1), CancellationToken.None);

        Assert.Equal([new GraphRange(Now, Now.AddHours(1)), new GraphRange(Now, Now.AddHours(1))], notifier.SentRanges);
        Assert.Equal(0, notifier.SettingsChangedCount);
    }
}
