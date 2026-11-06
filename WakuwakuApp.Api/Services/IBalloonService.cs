using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Works out the state of the shared balloon from the total number of clicks.
/// </summary>
public interface IBalloonService
{
    Task<BalloonState> GetStateAsync(CancellationToken cancellationToken);
}
