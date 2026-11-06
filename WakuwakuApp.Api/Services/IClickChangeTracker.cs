namespace WakuwakuApp.Api.Services;

/// <summary>
/// Remembers whether a click has been saved since the last notification.
/// </summary>
public interface IClickChangeTracker
{
    void MarkChanged();

    /// <summary>
    /// Returns whether there were changes, and clears them.
    /// </summary>
    bool TakeChanges();
}
