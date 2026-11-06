using Microsoft.AspNetCore.Mvc;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Controllers;

/// <summary>
/// The HTTP endpoint for the graph data.
/// </summary>
[ApiController]
[Route("api/stats")]
public class StatsController(IStatsService statsService) : ControllerBase
{
    [HttpGet]
    public Task<ClickStats> Get(CancellationToken cancellationToken)
    {
        return statsService.GetAsync(cancellationToken);
    }
}
