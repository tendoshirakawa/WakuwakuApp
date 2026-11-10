using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

// 学習メモ: 本物の Repository の代わりに渡す偽物。DB を使わずに、Service の計算だけを確かめられる。
// IClickRepository のインターフェースを挟んだ効果がここで出ている。
public class FakeClickRepository(params MinuteOffsetCount[] counts) : IClickRepository
{
    public DateTime? RequestedFrom { get; private set; }
    public DateTime? RequestedTo { get; private set; }
    public Click? SavedClick { get; private set; }
    public Exception? SaveError { get; init; }
    public long TotalClicks { get; init; }

    // Settable, so that a test can make the database fail once and then work again.
    public Exception? CountError { get; set; }

    public Task<long> CountAsync(CancellationToken cancellationToken) =>
        CountError is not null ? Task.FromException<long>(CountError) : Task.FromResult(TotalClicks);

    public Task AddAsync(Click click, CancellationToken cancellationToken)
    {
        if (SaveError is not null)
        {
            return Task.FromException(SaveError);
        }

        SavedClick = click;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MinuteOffsetCount>> GetCountsPerMinuteAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        RequestedFrom = from;
        RequestedTo = to;
        return Task.FromResult<IReadOnlyList<MinuteOffsetCount>>(counts);
    }
}

public class FakeEventSettingRepository(EventSetting setting) : IEventSettingRepository
{
    public Exception? SaveError { get; init; }

    public Task<EventSetting> GetAsync(CancellationToken cancellationToken) => Task.FromResult(setting);

    public Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken)
    {
        if (SaveError is not null)
        {
            return Task.FromException(SaveError);
        }

        setting.GraphStartAt = startAt;
        setting.GraphEndAt = endAt;
        return Task.CompletedTask;
    }

    public Task SaveViewerCountAsync(int viewerCount, CancellationToken cancellationToken)
    {
        if (SaveError is not null)
        {
            return Task.FromException(SaveError);
        }

        setting.ViewerCount = viewerCount;
        return Task.CompletedTask;
    }
}

public class FakeSegmentRepository(params Segment[] segments) : ISegmentRepository
{
    public IReadOnlyList<SegmentUpdate>? SavedUpdates { get; private set; }
    public bool UpdateResult { get; init; } = true;

    public Task<IReadOnlyList<Segment>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Segment>>(segments);

    public Task<bool> UpdateAsync(IReadOnlyList<SegmentUpdate> updates, CancellationToken cancellationToken)
    {
        SavedUpdates = updates;
        return Task.FromResult(UpdateResult);
    }
}

public class FakeGraphNotifier : IGraphNotifier
{
    public int ClicksChangedCount { get; private set; }
    public int SettingsChangedCount { get; private set; }
    public List<GraphRange> SentRanges { get; } = [];
    public BalloonState? LastBalloon { get; private set; }
    public Exception? SendError { get; set; }

    public Task NotifyClicksChangedAsync(BalloonState balloon, CancellationToken cancellationToken)
    {
        if (SendError is not null)
        {
            return Task.FromException(SendError);
        }

        ClicksChangedCount++;
        LastBalloon = balloon;
        return Task.CompletedTask;
    }

    public Task NotifySettingsChangedAsync(CancellationToken cancellationToken)
    {
        SettingsChangedCount++;
        return Task.CompletedTask;
    }

    public Task NotifyGraphRangeChangedAsync(GraphRange range, CancellationToken cancellationToken)
    {
        SentRanges.Add(range);
        return Task.CompletedTask;
    }
}
