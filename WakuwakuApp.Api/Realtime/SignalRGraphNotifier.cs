using Microsoft.AspNetCore.SignalR;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Realtime;

/// <summary>
/// Sends the change messages to every connected browser through SignalR.
/// </summary>
// 学習メモ: IHubContext は Hub の外(Service など)から送るための入口。Clients.All は接続中の全員を指す。
// ClicksChanged には風船の状態を入れる。ボタン画面は人数が多いので、各画面が DB に聞きに行かなくて済むようにしている(ADR-0007)。
// グラフのデータは大きいので通知に入れず、画面が API を読み直す(ADR-0006)。
public class SignalRGraphNotifier(IHubContext<WakuwakuHub> hubContext) : IGraphNotifier
{
    public Task NotifyClicksChangedAsync(BalloonState balloon, CancellationToken cancellationToken)
    {
        return hubContext.Clients.All.SendAsync("ClicksChanged", balloon, cancellationToken);
    }

    public Task NotifySettingsChangedAsync(CancellationToken cancellationToken)
    {
        return hubContext.Clients.All.SendAsync("SettingsChanged", cancellationToken);
    }

    // 学習メモ: 範囲は通知に入れて送る。グラフ画面は開いた時刻の前後1時間を表示していて、DB の範囲は使わない。
    // 「範囲が保存された」ことを値の比較で見分けると、同じ範囲で反映を押し直したときに気づけない。通知を分ければ、押すたびに必ず届く。
    public Task NotifyGraphRangeChangedAsync(GraphRange range, CancellationToken cancellationToken)
    {
        return hubContext.Clients.All.SendAsync("GraphRangeChanged", range, cancellationToken);
    }
}
