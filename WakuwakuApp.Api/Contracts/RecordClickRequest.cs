using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The JSON body of a click request.
/// ClientId is nullable so that [Required] can reject a request without it.
/// A plain Guid would turn a missing value into an empty Guid and pass the check.
/// </summary>
public record RecordClickRequest([Required] Guid? ClientId) : IValidatableObject
{
    // 学習メモ: [Required] は null だけを拒否し、00000000-0000-0000-0000-000000000000(Guid.Empty)は通してしまう。
    // crypto.randomUUID() が全部 0 を返すことはないので、届いたら手で作ったリクエストと分かる。ここで 400 にする。
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ClientId == Guid.Empty)
        {
            yield return new ValidationResult("ClientId must not be all zeros.", [nameof(ClientId)]);
        }
    }
}
