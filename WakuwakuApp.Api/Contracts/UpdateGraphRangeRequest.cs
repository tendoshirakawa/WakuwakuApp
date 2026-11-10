using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The JSON body of a request to set the graph range.
/// DateTimeOffset keeps the time zone in the request, so any offset can be turned into UTC.
/// </summary>
// 学習メモ: IValidatableObject は「2つの値を比べる」ような、属性だけでは書けないチェックを書くための仕組み。
// ここで返したエラーも [Required] と同じように、Controller のメソッドが動く前に 400 になる。
public record UpdateGraphRangeRequest(
    [Required] DateTimeOffset? StartAt,
    [Required] DateTimeOffset? EndAt) : IValidatableObject
{
    // One bar for each minute, so a wider range would make the bars too thin to read.
    public static readonly TimeSpan MaxRange = TimeSpan.FromHours(24);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartAt is null || EndAt is null)
        {
            yield break; // [Required] reports this case.
        }

        if (FindProblem(StartAt.Value, EndAt.Value) is { } problem)
        {
            yield return new ValidationResult(problem, [nameof(StartAt), nameof(EndAt)]);
        }
    }

    /// <summary>
    /// Returns what is wrong with a graph range, or null when it can be used.
    /// StatsQuery uses the same rules, so a range that can be saved can also be shown.
    /// </summary>
    public static string? FindProblem(DateTimeOffset start, DateTimeOffset end)
    {
        if (!AllowedTimes.Contains(start) || !AllowedTimes.Contains(end))
        {
            return AllowedTimes.Message;
        }
        if (end <= start)
        {
            return "The end must be after the start.";
        }
        if (end - start > MaxRange)
        {
            return "The range must be 24 hours or less.";
        }
        return null;
    }
}
