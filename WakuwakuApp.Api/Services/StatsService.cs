using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Works out the graph range, fills in the minutes that have no clicks, adds up the cumulative total,
/// finds the session of each minute, and works out the clicks per viewer.
/// </summary>
public class StatsService(
    IClickRepository clickRepository,
    IEventSettingRepository settingRepository,
    ISegmentRepository segmentRepository,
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
        var segments = WithEnds(await segmentRepository.GetAllAsync(cancellationToken));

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
            var minute = from.AddMinutes(offset);
            minutes.Add(new MinuteClicks(minute, count, cumulative, FindSegmentId(segments, minute)));
        }

        // 学習メモ: 分子はグラフの積算の最後の値と同じ。グラフに見えている数字と食い違わないようにしている。
        // int どうしの割り算は小数が切り捨てられるので、double に変換してから割る。
        // 保存のたびではなく取得のたびに計算するので、視聴者数を変えると過去の分も計算し直される。
        // is { } viewers and > 0 は「null でなく、0 より大きいとき」だけ viewers に値が入るパターン。
        // API は1以上しか受け付けないが、DB を直接変えられても、0 で割って Infinity になり JSON で失敗しないように確かめている。
        double? clicksPerViewer = setting.ViewerCount is { } viewers and > 0
            ? (double)cumulative / viewers
            : null;

        return new ClickStats(from, to, minutes, clicksPerViewer);
    }

    // 学習メモ: 開始は含み、終了は含まない。11:00 に終わるセッションと 11:00 に始まるセッションが並んでも、1分が2つに入らない。
    // 開始がないセッションは WithEnds で除いてある。
    private static int? FindSegmentId(IReadOnlyList<(int Id, DateTime Start, DateTime End)> segments, DateTime minute)
    {
        return segments
            .Where(s => s.Start <= minute && minute < s.End)
            .Select(s => (int?)s.Id)
            .FirstOrDefault();
    }

    // Gives every session that has a start its end. A session with no end lasts until the next session starts,
    // or for ever when no session comes after it.
    private static List<(int Id, DateTime Start, DateTime End)> WithEnds(IReadOnlyList<Segment> segments)
    {
        var started = segments
            .Where(s => s.StartedAt is not null)
            .OrderBy(s => s.StartedAt)
            .ToList();

        return started
            .Select((segment, index) => (
                segment.Id,
                segment.StartedAt!.Value,
                segment.EndedAt ?? (index + 1 < started.Count ? started[index + 1].StartedAt!.Value : DateTime.MaxValue)))
            .ToList();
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
