using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// The SQL Server version of the click repository, using Entity Framework Core.
/// </summary>
// 学習メモ: Repository は DB とのやり取りだけを書く場所。Service は DB の細かい書き方を知らなくて済む。
// 「1分ごとのクリック数を取得する」のような読み取り処理もここに書く。
public class ClickRepository(AppDbContext dbContext) : IClickRepository
{
    public async Task AddAsync(Click click, CancellationToken cancellationToken)
    {
        // Each click is saved on its own, so it is in the database before the response is sent.
        dbContext.Clicks.Add(click);// 保存するクリックを登録する
        // 学習メモ: この await でDBを待ち始めると、「まだ処理中」の Task を呼び出し元に返すことがある。
        await dbContext.SaveChangesAsync(cancellationToken); // DBに書き込む
    }

    public Task<long> CountAsync(CancellationToken cancellationToken)
    {
        return dbContext.Clicks.LongCountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MinuteOffsetCount>> GetCountsPerMinuteAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        // 学習メモ: GroupBy と Count は SQL の GROUP BY と COUNT になり、DB の中で集計される。
        // 全件を C# に読み込んでから数えないので、クリックが何万件あっても返すのは1分につき1行で済む。
        // DateDiffMinute は SQL Server の DATEDIFF。経過時間ではなく、分の境界をまたいだ回数を数える。
        // 10:00:59 と 10:01:00 は1秒差でも 1 になる。from が分ちょうどなら結果が「何分目か」に一致するので、StatsService で切り捨てている。
        return await dbContext.Clicks
            .AsNoTracking()
            .Where(c => c.ClickedAt >= from && c.ClickedAt < to)
            .GroupBy(c => EF.Functions.DateDiffMinute(from, c.ClickedAt))
            .Select(g => new MinuteOffsetCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
    }
}
