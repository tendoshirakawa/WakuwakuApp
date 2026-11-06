namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// A session as sent to the graph page. Times are null until someone sets them.
/// </summary>
public record SegmentResponse(int Id, string Name, string Color, DateTime? StartedAt, DateTime? EndedAt);
