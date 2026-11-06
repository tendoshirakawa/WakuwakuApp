using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Creates a click with the current time and saves it.
/// TimeProvider is injected so that unit tests can set a fixed time.
/// </summary>
// 学習メモ: : IClickService と書いたクラスは約束を守る義務があり、RecordAsync を書かないとコンパイルエラーになる。
// Service は「何をするか」を決め、DBでどう実行するかは Repository に任せる。
public class ClickService(IClickRepository clickRepository, TimeProvider timeProvider) : IClickService
{
    public Task RecordAsync(Guid clientId, CancellationToken cancellationToken)
    {
        var click = new Click
        {
            ClientId = clientId,
            ClickedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        // 学習メモ: Repository の処理の後にここへ戻るのは、このメソッドが呼び出し元だから。
        // ただし AddAsync は非同期なので、保存が終わる前に戻ることがある。ここに戻っても保存完了とは限らない。
        // まだ処理中かもしれない Task を、そのまま Controller に返している。
        return clickRepository.AddAsync(click, cancellationToken);
    }
}
