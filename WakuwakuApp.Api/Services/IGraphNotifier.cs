using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Tells every open page that the data has changed.
/// </summary>
// 学習メモ: Service は SignalR を直接知らず、このインターフェースだけを使う。単体テストでは偽物に差し替えられる。
public interface IGraphNotifier
{
    /// <summary>
    /// Tells pages that clicks were saved, and sends the balloon to all of them at once (ADR-0007).
    /// </summary>
    Task NotifyClicksChangedAsync(BalloonState balloon, CancellationToken cancellationToken);

    /// <summary>
    /// Tells pages that the viewer count or the sessions were saved. Pages read them again.
    /// </summary>
    Task NotifySettingsChangedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Sends a graph range that was just saved, so that every open page shows it.
    /// </summary>
    Task NotifyGraphRangeChangedAsync(GraphRange range, CancellationToken cancellationToken);
}
