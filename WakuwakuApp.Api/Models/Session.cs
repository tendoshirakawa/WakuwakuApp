namespace WakuwakuApp.Api.Models;

/// <summary>
/// One event, such as a 90-minute talk session. Each click belongs to one session.
/// </summary>
public class Session
{
    public int Id { get; set; }
    public required string Name { get; set; }

    // All times are stored in UTC.
    public DateTime StartedAt { get; set; }

    // Null while the session has not ended.
    public DateTime? EndedAt { get; set; }
}
