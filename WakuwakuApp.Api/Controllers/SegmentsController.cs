using Microsoft.AspNetCore.Mvc;
using WakuwakuApp.Api.Contracts;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Controllers;

/// <summary>
/// The HTTP endpoints for the sessions shown on the graph.
/// </summary>
[ApiController]
[Route("api/segments")]
public class SegmentsController(ISegmentService segmentService) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<SegmentResponse>> GetAll(CancellationToken cancellationToken)
    {
        var segments = await segmentService.GetAllAsync(cancellationToken);
        return segments
            .Select(s => new SegmentResponse(s.Id, s.Name, s.Color, s.StartedAt, s.EndedAt))
            .ToList();
    }

    /// <summary>
    /// Saves all sessions. This runs when the Apply button is pressed.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> Update(
        UpdateSegmentsRequest request,
        CancellationToken cancellationToken)
    {
        // Validation has already rejected missing values, so the ! operators are safe here.
        var updates = request.Segments!
            .Select(s => new SegmentUpdate(s.Id, s.Name!, s.StartedAt?.UtcDateTime, s.EndedAt?.UtcDateTime))
            .ToList();

        var isSaved = await segmentService.UpdateAsync(updates, cancellationToken);
        return isSaved ? NoContent() : BadRequest();
    }
}
