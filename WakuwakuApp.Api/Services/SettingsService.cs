using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Passes settings to the repository. Controllers always go through a service, as they do for clicks.
/// </summary>
public class SettingsService(IEventSettingRepository settingRepository) : ISettingsService
{
    public Task<EventSetting> GetAsync(CancellationToken cancellationToken)
    {
        return settingRepository.GetAsync(cancellationToken);
    }

    public Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken)
    {
        return settingRepository.SaveGraphRangeAsync(startAt, endAt, cancellationToken);
    }

    public Task SaveViewerCountAsync(int viewerCount, CancellationToken cancellationToken)
    {
        return settingRepository.SaveViewerCountAsync(viewerCount, cancellationToken);
    }
}
