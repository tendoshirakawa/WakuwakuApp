using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Works out the data for the graph.
/// </summary>
public interface IStatsService
{
    /// <summary>
    /// Returns the clicks and the cumulative total for each minute of the saved graph range,
    /// or of the hour either side of now when no range is saved.
    /// A minute with no clicks has a count of 0.
    /// </summary>
    Task<ClickStats> GetAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the same data for the given range, in UTC, instead of the saved one.
    /// </summary>
    Task<ClickStats> GetAsync(DateTime from, DateTime to, CancellationToken cancellationToken);
}
