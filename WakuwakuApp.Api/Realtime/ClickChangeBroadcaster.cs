using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Realtime;

/// <summary>
/// Checks once a second whether clicks were saved, and if so sends one message to all pages.
/// </summary>
// 学習メモ: BackgroundService はリクエストとは別に、アプリが動いている間ずっと動く処理。
// クリックごとに通知すると、毎秒数百回の通知のたびに全画面がグラフを取り直す。1秒に1回にまとめて負荷を抑えている(ADR-0006)。
public class ClickChangeBroadcaster(
    IClickChangeTracker changeTracker,
    IGraphNotifier notifier,
    ILogger<ClickChangeBroadcaster> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await BroadcastIfChangedAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The app is stopping, so there is nothing more to do.
        }
    }

    /// <summary>
    /// Sends one message if clicks were saved since the last call.
    /// </summary>
    public async Task BroadcastIfChangedAsync(CancellationToken cancellationToken)
    {
        if (!changeTracker.TakeChanges())
        {
            return;
        }

        try
        {
            await notifier.NotifyClicksChangedAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // 学習メモ: BackgroundService で処理されない例外が起きると、既定ではアプリ全体が止まる。ここで受け止めて止まらないようにしている。
            // SignalR は接続ごとの失敗を内部で処理するので、ここに来ることは少ない。
            // The flag is set again so that the next tick tries again.
            logger.LogWarning(exception, "Could not send the clicks changed message.");
            changeTracker.MarkChanged();
        }
    }
}
