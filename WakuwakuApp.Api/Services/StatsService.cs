using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Works out the graph range, fills in the minutes that have no clicks, and adds up the cumulative total.
/// </summary>
public class StatsService(
    IClickRepository clickRepository,
    IEventSettingRepository settingRepository,
    TimeProvider timeProvider) : IStatsService
{
    // The range to show when nobody has set one yet.
    private static readonly TimeSpan DefaultRange = TimeSpan.FromHours(2);

    public async Task<ClickStats> GetAsync(CancellationToken cancellationToken)
    {
        var setting = await settingRepository.GetAsync(cancellationToken);
        var (from, to) = GetRange(setting);

        var counts = await clickRepository.GetCountsPerMinuteAsync(from, to, cancellationToken);
        var countByOffset = counts.ToDictionary(c => c.MinuteOffset, c => c.Count);

        // 学習メモ: DB はクリックがあった分の行しか返さない。そのままだと0回の分の棒が抜けて、横軸の時間がずれる。
        // そこで範囲の全部の分を順に作り、辞書になければ 0 にしている。
        var minuteCount = (int)(to - from).TotalMinutes;
        var minutes = new List<MinuteClicks>(minuteCount);

        // 学習メモ: 累積は「ここまでの合計」なので、各分の件数を順に足していく。範囲の開始を0として数える。
        // 推移と同じ count から計算するので、2つのグラフが矛盾しない。
        var cumulative = 0;
        for (var offset = 0; offset < minuteCount; offset++)
        {
            var count = countByOffset.GetValueOrDefault(offset);
            cumulative += count;
            minutes.Add(new MinuteClicks(from.AddMinutes(offset), count, cumulative));
        }

        return new ClickStats(from, to, minutes);
    }

    private (DateTime From, DateTime To) GetRange(EventSetting setting)
    {
        if (setting.GraphStartAt is { } startAt && setting.GraphEndAt is { } endAt)
        {
            return (FloorToMinute(startAt), CeilingToMinute(endAt));
        }

        // The current minute is included so that a new click appears on the graph.
        var to = FloorToMinute(timeProvider.GetUtcNow().UtcDateTime).AddMinutes(1);
        return (to - DefaultRange, to);
    }

    // 学習メモ: DateTime.Ticks は時刻を整数にしたもの。1分の Ticks で割った余りを引くと、秒以下を切り捨てられる。
    private static DateTime FloorToMinute(DateTime value)
    {
        return new DateTime(value.Ticks - value.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
    }

    private static DateTime CeilingToMinute(DateTime value)
    {
        var floor = FloorToMinute(value);
        return floor == value ? floor : floor.AddMinutes(1);
    }
}
