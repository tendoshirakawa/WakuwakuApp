using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// Reads and saves the event settings.
/// </summary>
public interface IEventSettingRepository
{
    Task<EventSetting> GetAsync(CancellationToken cancellationToken);

    Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken);

    Task SaveViewerCountAsync(int viewerCount, CancellationToken cancellationToken);
}
