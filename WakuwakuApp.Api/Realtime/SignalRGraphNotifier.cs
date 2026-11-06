using Microsoft.AspNetCore.SignalR;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Realtime;

/// <summary>
/// Sends the change messages to every connected browser through SignalR.
/// The messages carry no data. Each page reads the new data from the API.
/// </summary>
// 学習メモ: IHubContext は Hub の外(Service など)から送るための入口。Clients.All は接続中の全員を指す。
// 通知に中身を入れないのは、画面ごとに必要なデータの取得は既存の API に任せ、経路を1つにするため。
public class SignalRGraphNotifier(IHubContext<WakuwakuHub> hubContext) : IGraphNotifier
{
    public Task NotifyClicksChangedAsync(CancellationToken cancellationToken)
    {
        return hubContext.Clients.All.SendAsync("ClicksChanged", cancellationToken);
    }

    public Task NotifySettingsChangedAsync(CancellationToken cancellationToken)
    {
        return hubContext.Clients.All.SendAsync("SettingsChanged", cancellationToken);
    }
}
