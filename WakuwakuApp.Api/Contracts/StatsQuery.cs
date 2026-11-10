using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The optional range in the query string of GET /api/stats, such as ?from=2026-11-10T13:00:00Z&amp;to=2026-11-10T15:00:00Z.
/// Without it, the saved range is used.
/// </summary>
// 学習メモ: グラフ画面は、開いた時刻の前後1時間を表示する。保存した範囲とは別なので、画面が範囲を送る。
// 保存した範囲は、反映ボタンを押したときに、開いている全員の画面をそろえるために使う。
// 保存と同じ決まり(UpdateGraphRangeRequest.FindProblem)で確かめるので、24時間を超える範囲などは 400 になる。
public record StatsQuery(DateTimeOffset? From, DateTimeOffset? To) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is null && To is null)
        {
            yield break;
        }

        if (From is null || To is null)
        {
            yield return new ValidationResult("Give both from and to, or neither.", [nameof(From), nameof(To)]);
        }
        else if (UpdateGraphRangeRequest.FindProblem(From.Value, To.Value) is { } problem)
        {
            yield return new ValidationResult(problem, [nameof(From), nameof(To)]);
        }
    }
}
