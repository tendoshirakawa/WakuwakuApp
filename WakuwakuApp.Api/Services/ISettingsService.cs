using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Reads and saves the settings entered on the graph page.
/// </summary>
public interface ISettingsService
{
    Task<EventSetting> GetAsync(CancellationToken cancellationToken);

    Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken);

    Task SaveViewerCountAsync(int viewerCount, CancellationToken cancellationToken);
}
