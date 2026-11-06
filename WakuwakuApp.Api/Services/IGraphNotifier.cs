namespace WakuwakuApp.Api.Services;

/// <summary>
/// Tells every open page that the graph data has changed.
/// </summary>
// 学習メモ: Service は SignalR を直接知らず、このインターフェースだけを使う。単体テストでは偽物に差し替えられる。
public interface IGraphNotifier
{
    Task NotifyClicksChangedAsync(CancellationToken cancellationToken);

    Task NotifySettingsChangedAsync(CancellationToken cancellationToken);
}
