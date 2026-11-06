using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Reads and saves sessions. Names are tidied before they are saved.
/// </summary>
public class SegmentService(ISegmentRepository segmentRepository) : ISegmentService
{
    public Task<IReadOnlyList<Segment>> GetAllAsync(CancellationToken cancellationToken)
    {
        return segmentRepository.GetAllAsync(cancellationToken);
    }

    public Task<bool> UpdateAsync(IReadOnlyList<SegmentUpdate> updates, CancellationToken cancellationToken)
    {
        var trimmed = updates.Select(update => update with { Name = update.Name.Trim() }).ToList();
        return segmentRepository.UpdateAsync(trimmed, cancellationToken);
    }
}
