using Microsoft.AspNetCore.Mvc;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Controllers;

/// <summary>
/// The HTTP endpoint for the balloon. A page calls this once when it opens.
/// After that, updates arrive through SignalR.
/// </summary>
[ApiController]
[Route("api/balloon")]
public class BalloonController(IBalloonService balloonService) : ControllerBase
{
    [HttpGet]
    public Task<BalloonState> Get(CancellationToken cancellationToken)
    {
        return balloonService.GetStateAsync(cancellationToken);
    }
}
