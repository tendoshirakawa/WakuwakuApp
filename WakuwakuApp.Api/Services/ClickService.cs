using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Creates a click with the current time and saves it.
/// TimeProvider is injected so that unit tests can set a fixed time.
/// </summary>
// 学習メモ: : IClickService と書いたクラスは約束を守る義務があり、RecordAsync を書かないとコンパイルエラーになる。
// Service は「何をするか」を決め、DBでどう実行するかは Repository に任せる。
public class ClickService(
    IClickRepository clickRepository,
    IClickChangeTracker changeTracker,
    TimeProvider timeProvider) : IClickService
{
    public async Task RecordAsync(Guid clientId, CancellationToken cancellationToken)
    {
        var click = new Click
        {
            ClientId = clientId,
            ClickedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        // 学習メモ: Repository の処理の後にここへ戻るのは、このメソッドが呼び出し元だから。
        // AddAsync は非同期なので、保存が終わる前に戻ることがある。await はその Task の完了を待ってから次の行へ進む。
        // 以前は Task をそのまま返していたが、保存が済んでから印を付ける処理が増えたので、async と await が必要になった。
        await clickRepository.AddAsync(click, cancellationToken);

        // Marked only after the save, so that a page reading the stats always sees this click.
        changeTracker.MarkChanged();
    }
}
