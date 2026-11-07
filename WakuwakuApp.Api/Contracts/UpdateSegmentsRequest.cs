using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The values for one session. Leave both times empty for a session that has no time yet.
/// Leave only the end empty for a session that lasts until the next session starts.
/// </summary>
public record SegmentInput(
    int Id,
    [Required, StringLength(100)] string? Name,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndedAt);

/// <summary>
/// The JSON body of a request to save the sessions. The Apply button sends all of them together.
/// </summary>
// 学習メモ: 1件ずつ保存する場合、2つのセッションの時間を入れ替えるときは、どちらを先に保存しても途中の状態が重なって失敗する。
// 全部をまとめて受け取れば、完成した状態を1回で検証し、1つのトランザクションで保存できる。
public record UpdateSegmentsRequest([Required] IReadOnlyList<SegmentInput>? Segments) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Segments is null)
        {
            yield break; // [Required] reports this case.
        }

        // 学習メモ: [Required] はリストそのものを見るだけで、中の要素が null かは調べない。ここで確かめないと下で例外になる。
        if (Segments.Count == 0 || Segments.Any(s => s is null))
        {
            yield return Error("Every session must be sent.");
            yield break;
        }

        if (Segments.Select(s => s.Id).Distinct().Count() != Segments.Count)
        {
            yield return Error("Each session can be sent only once.");
        }

        foreach (var segment in Segments)
        {
            // 学習メモ: 当日は終わりの時刻が分からないまま次のセッションが始まることがあるので、開始だけでも保存できる。
            // 終了が空のセッションは、次のセッションの開始まで続く(後にセッションがなければ、グラフの終わりまで)。
            // 終了だけがあるセッションは、いつ始まったか決められないので受け付けない。
            if (segment.StartedAt is null && segment.EndedAt is not null)
            {
                yield return Error($"Session {segment.Id} needs a start.");
            }
            else if ((segment.StartedAt is { } startedAt && !AllowedTimes.Contains(startedAt))
                || (segment.EndedAt is { } endedAt && !AllowedTimes.Contains(endedAt)))
            {
                yield return Error($"Session {segment.Id}: {AllowedTimes.Message}");
            }
            else if (segment.EndedAt <= segment.StartedAt)
            {
                yield return Error($"Session {segment.Id} must end after it starts.");
            }
            else if (!IsWholeMinute(segment.StartedAt) || !IsWholeMinute(segment.EndedAt))
            {
                yield return Error($"Session {segment.Id} must start and end on a whole minute.");
            }
        }

        // Each minute has one color on the graph, so two sessions cannot share a minute.
        var started = Segments
            .Where(s => s.StartedAt is not null)
            .OrderBy(s => s.StartedAt)
            .ToList();

        // 学習メモ: 開始の順に並べると、重なりがあるなら必ず隣どうしで見つかる。全部の組み合わせを比べなくて済む。
        // 終了が空のセッションは次の開始で終わるので、後ろのセッションと重なることはない。ただし開始が同じだと長さが0になるので断る。
        foreach (var (earlier, later) in started.Zip(started.Skip(1)))
        {
            if (later.StartedAt < (earlier.EndedAt ?? later.StartedAt) || later.StartedAt == earlier.StartedAt)
            {
                yield return Error($"Sessions {earlier.Id} and {later.Id} overlap.");
            }
        }
    }

    // The graph has one bar for each minute, so a session with seconds could not be colored correctly.
    private static bool IsWholeMinute(DateTimeOffset? time)
    {
        return time is null || time.Value.Ticks % TimeSpan.TicksPerMinute == 0;
    }

    private static ValidationResult Error(string message)
    {
        return new ValidationResult(message, [nameof(Segments)]);
    }
}
