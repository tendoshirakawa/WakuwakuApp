using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// The rules for the sessions shown on the graph.
/// </summary>
public interface ISegmentService
{
    Task<IReadOnlyList<Segment>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves all sessions together. Returns false if the updates do not cover exactly the existing sessions.
    /// </summary>
    Task<bool> UpdateAsync(IReadOnlyList<SegmentUpdate> updates, CancellationToken cancellationToken);
}
