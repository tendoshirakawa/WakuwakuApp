using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The JSON body of a click request.
/// ClientId is nullable so that [Required] can reject a request without it.
/// A plain Guid would turn a missing value into an empty Guid and pass the check.
/// </summary>
public record RecordClickRequest([Required] Guid? ClientId);
