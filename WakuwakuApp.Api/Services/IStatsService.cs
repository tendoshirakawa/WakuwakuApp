using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Works out the data for the graph.
/// </summary>
public interface IStatsService
{
    /// <summary>
    /// Returns the clicks and the cumulative total for each minute of the graph range.
    /// A minute with no clicks has a count of 0.
    /// </summary>
    Task<ClickStats> GetAsync(CancellationToken cancellationToken);
}
