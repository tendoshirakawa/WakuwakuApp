using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// The SQL Server version of the click repository, using Entity Framework Core.
/// </summary>
// 学習メモ: Repository は DB とのやり取りだけを書く場所。Service は DB の細かい書き方を知らなくて済む。
// 今後は「1分ごとのクリック数を取得する」のような読み取り処理もここに増える。
public class ClickRepository(AppDbContext dbContext) : IClickRepository
{
    public async Task AddAsync(Click click, CancellationToken cancellationToken)
    {
        // Each click is saved on its own, so it is in the database before the response is sent.
        dbContext.Clicks.Add(click);// 保存するクリックを登録する
        // 学習メモ: この await でDBを待ち始めると、「まだ処理中」の Task を呼び出し元に返すことがある。
        await dbContext.SaveChangesAsync(cancellationToken); // DBに書き込む
    }
}
