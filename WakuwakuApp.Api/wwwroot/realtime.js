// Opens the SignalR connection that tells a page when the data changes. Both pages use this file.

const RECONNECT_DELAY_MS = 5000;

// handlers: the functions to run for each message, by message name.
// onConnected: runs each time the connection is made, including after a reconnect.
// onProblem: receives a message to show while there is no connection.
// 学習メモ: connection.on で「この名前の通知が来たら、この関数を動かす」と登録する。名前は SignalRGraphNotifier と同じにする。
// withAutomaticReconnect の既定は4回試すと諦め、最初の接続の失敗は再試行しない。
// 面接のデモでは回線が切れることもあるので、再接続は諦めないようにし、最初の接続は自分で再試行している。
// 切れている間の変化は届かないので、onConnected で読み直してもらう。
function startRealtime({ handlers, onConnected, onProblem }) {
  if (typeof signalR === "undefined") {
    onProblem("リアルタイム更新の部品を読み込めませんでした。再読み込みしてください");
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/wakuwaku")
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: (context) => (context.previousRetryCount === 0 ? 0 : RECONNECT_DELAY_MS)
    })
    .build();

  // 学習メモ: onConnected は try の外で呼ぶ。中に置くと、onConnected の中のエラーも「接続の失敗」として扱われ、
  // つながっているのに connect をもう一度呼んでしまう。start はつながっている間は失敗するので、案内が消えなくなる。
  async function connect() {
    try {
      await connection.start();
    } catch {
      onProblem("サーバーに接続できません。再接続しています");
      setTimeout(connect, RECONNECT_DELAY_MS);
      return;
    }
    onConnected();
  }

  for (const [name, handler] of Object.entries(handlers)) {
    connection.on(name, handler);
  }
  connection.onreconnecting(() => onProblem("接続が切れました。再接続しています"));
  connection.onreconnected(onConnected);
  connection.onclose(() => {
    onProblem("接続が切れました。再接続しています");
    setTimeout(connect, RECONNECT_DELAY_MS);
  });

  connect();
}
