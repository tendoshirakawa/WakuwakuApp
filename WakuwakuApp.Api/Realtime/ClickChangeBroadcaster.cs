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
    IServiceScopeFactory scopeFactory,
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
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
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
            // 学習メモ: このクラスは Singleton だが、BalloonService が使う DbContext は Scoped。
            // リクエストの外なので、1回分のスコープを自分で作り、終わったら using で破棄する。
            await using var scope = scopeFactory.CreateAsyncScope();
            var balloonService = scope.ServiceProvider.GetRequiredService<IBalloonService>();
            var balloon = await balloonService.GetStateAsync(cancellationToken);

            await notifier.NotifyClicksChangedAsync(balloon, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // 学習メモ: BackgroundService で処理されない例外が起きると、既定ではアプリ全体が止まる。ここで受け止めて止まらないようにしている。
            // DB が一時的に使えないときなどに、ここへ来る。
            // The flag is set again so that the next tick tries again.
            logger.LogWarning(exception, "Could not send the clicks changed message.");
            changeTracker.MarkChanged();
        }
    }
}
