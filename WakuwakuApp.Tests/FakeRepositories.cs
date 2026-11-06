using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Tests;

// 学習メモ: 本物の Repository の代わりに渡す偽物。DB を使わずに、Service の計算だけを確かめられる。
// IClickRepository のインターフェースを挟んだ効果がここで出ている。
public class FakeClickRepository(params MinuteOffsetCount[] counts) : IClickRepository
{
    public DateTime? RequestedFrom { get; private set; }
    public DateTime? RequestedTo { get; private set; }

    public Task AddAsync(Click click, CancellationToken cancellationToken) => Task.CompletedTask;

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
    public Task<EventSetting> GetAsync(CancellationToken cancellationToken) => Task.FromResult(setting);

    public Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken)
    {
        setting.GraphStartAt = startAt;
        setting.GraphEndAt = endAt;
        return Task.CompletedTask;
    }
}
