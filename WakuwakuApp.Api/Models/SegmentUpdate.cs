namespace WakuwakuApp.Api.Models;

/// <summary>
/// The new values for one session. Times are in UTC.
/// </summary>
public record SegmentUpdate(int Id, string Name, DateTime? StartedAt, DateTime? EndedAt);
