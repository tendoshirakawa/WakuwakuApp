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

        if (!AllowedTimes.Contains(StartAt.Value) || !AllowedTimes.Contains(EndAt.Value))
        {
            yield return new ValidationResult(AllowedTimes.Message, [nameof(StartAt), nameof(EndAt)]);
        }
        else if (EndAt <= StartAt)
        {
            yield return new ValidationResult("EndAt must be after StartAt.", [nameof(EndAt)]);
        }
        else if (EndAt - StartAt > MaxRange)
        {
            yield return new ValidationResult("The range must be 24 hours or less.", [nameof(EndAt)]);
        }
    }
}
