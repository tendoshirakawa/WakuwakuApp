using Microsoft.AspNetCore.Mvc;
using WakuwakuApp.Api.Contracts;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Controllers;

/// <summary>
/// The HTTP endpoints for the settings on the graph page.
/// </summary>
[ApiController]
[Route("api/settings")]
public class SettingsController(ISettingsService settingsService) : ControllerBase
{
    [HttpGet]
    public async Task<SettingsResponse> Get(CancellationToken cancellationToken)
    {
        var setting = await settingsService.GetAsync(cancellationToken);
        return new SettingsResponse(setting.GraphStartAt, setting.GraphEndAt, setting.ViewerCount);
    }

    /// <summary>
    /// Saves the graph range. This runs when the Apply button is pressed.
    /// </summary>
    // 学習メモ: PUT は「この内容に置き換える」という意味。同じ内容で何回送っても結果が変わらない。
    [HttpPut("graph-range")]
    public async Task<IActionResult> UpdateGraphRange(
        UpdateGraphRangeRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] has already rejected missing values, so Value is safe here.
        await settingsService.SaveGraphRangeAsync(
            request.StartAt!.Value.UtcDateTime,
            request.EndAt!.Value.UtcDateTime,
            cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Saves the number of viewers. This runs when the number on the graph page is changed.
    /// </summary>
    [HttpPut("viewer-count")]
    public async Task<IActionResult> UpdateViewerCount(
        UpdateViewerCountRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] has already rejected a missing value, so Value is safe here.
        await settingsService.SaveViewerCountAsync(request.ViewerCount!.Value, cancellationToken);
        return NoContent();
    }
}
