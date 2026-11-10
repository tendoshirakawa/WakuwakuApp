using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Saves settings and tells every open page. Controllers always go through a service, as they do for clicks.
/// </summary>
public class SettingsService(
    IEventSettingRepository settingRepository,
    IGraphNotifier notifier) : ISettingsService
{
    public Task<EventSetting> GetAsync(CancellationToken cancellationToken)
    {
        return settingRepository.GetAsync(cancellationToken);
    }

    public async Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken)
    {
        await settingRepository.SaveGraphRangeAsync(startAt, endAt, cancellationToken);

        // The save is finished, so other pages are told even if this request is cancelled now.
        await notifier.NotifyGraphRangeChangedAsync(new GraphRange(startAt, endAt), CancellationToken.None);
    }

    public async Task SaveViewerCountAsync(int viewerCount, CancellationToken cancellationToken)
    {
        await settingRepository.SaveViewerCountAsync(viewerCount, cancellationToken);

        // The save is finished, so other pages are told even if this request is cancelled now.
        await notifier.NotifySettingsChangedAsync(CancellationToken.None);
    }
}
