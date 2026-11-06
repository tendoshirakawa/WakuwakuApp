namespace WakuwakuApp.Api.Models;

/// <summary>
/// One press of the Wakuwaku button.
/// </summary>
public class Click
{
    // long instead of int so that IDs never run out, even if the app is used for many events.
    public long Id { get; set; }

    public int SessionId { get; set; }

    // Identifies the browser that sent the click. It is not a user account.
    public Guid ClientId { get; set; }

    // The server time of the click, in UTC.
    // The server sets this value so that a wrong clock on a phone cannot affect the graph.
    public DateTime ClickedAt { get; set; }
}
