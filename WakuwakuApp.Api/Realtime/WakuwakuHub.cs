using Microsoft.AspNetCore.SignalR;

namespace WakuwakuApp.Api.Realtime;

/// <summary>
/// The SignalR connection point for browsers. Messages only go from the server to the browsers,
/// so the hub needs no methods of its own.
/// </summary>
// 学習メモ: 普通の HTTP はブラウザから聞かないと返事が来ない。SignalR は接続を開いたままにして、サーバーから送れるようにする。
// AWS 版は約1秒ごとに DB を見に行っていたが、ここでは変化があったときだけサーバーが知らせる。
public class WakuwakuHub : Hub
{
}
