using Microsoft.AspNetCore.Mvc;
using WakuwakuApp.Api.Contracts;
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
    // 学習メモ: [FromQuery] を付けると、URL の ?from=...&to=... が StatsQuery の From と To に入る(大文字と小文字は区別しない)。
    [HttpGet]
    public Task<ClickStats> Get([FromQuery] StatsQuery query, CancellationToken cancellationToken)
    {
        // The query has been checked, so either both times are there or neither is.
        return query is { From: { } from, To: { } to }
            ? statsService.GetAsync(from.UtcDateTime, to.UtcDateTime, cancellationToken)
            : statsService.GetAsync(cancellationToken);
    }
}
