using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The JSON body of a request to set the number of viewers.
/// The minimum is 1 because the clicks per viewer are divided by this number.
/// ViewerCount is nullable so that [Required] can reject a request without it.
/// A plain int would turn a missing value into 0.
/// </summary>
public record UpdateViewerCountRequest([Required, Range(1, 1_000_000)] int? ViewerCount);
