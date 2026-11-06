using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Reads and saves sessions. Names are tidied before they are saved, and every open page is told afterwards.
/// </summary>
public class SegmentService(ISegmentRepository segmentRepository, IGraphNotifier notifier) : ISegmentService
{
    public Task<IReadOnlyList<Segment>> GetAllAsync(CancellationToken cancellationToken)
    {
        return segmentRepository.GetAllAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(IReadOnlyList<SegmentUpdate> updates, CancellationToken cancellationToken)
    {
        var trimmed = updates.Select(update => update with { Name = update.Name.Trim() }).ToList();
        var isSaved = await segmentRepository.UpdateAsync(trimmed, cancellationToken);

        if (isSaved)
        {
            // The save is finished, so other pages are told even if this request is cancelled now.
            await notifier.NotifySettingsChangedAsync(CancellationToken.None);
        }

        return isSaved;
    }
}
