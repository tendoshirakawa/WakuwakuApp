using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// Reads and saves the sessions shown on the graph.
/// </summary>
public interface ISegmentRepository
{
    /// <summary>
    /// Returns all sessions in Id order.
    /// </summary>
    Task<IReadOnlyList<Segment>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves all sessions in one transaction. Returns false, and saves nothing, unless the updates
    /// cover exactly the sessions in the database. This keeps the overlap check complete.
    /// The updates must not repeat an Id. The request validation checks this first.
    /// </summary>
    Task<bool> UpdateAsync(IReadOnlyList<SegmentUpdate> updates, CancellationToken cancellationToken);
}
