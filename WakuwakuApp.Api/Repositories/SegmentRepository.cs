using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// The SQL Server version of the session repository, using Entity Framework Core.
/// </summary>
public class SegmentRepository(AppDbContext dbContext) : ISegmentRepository
{
    public async Task<IReadOnlyList<Segment>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Segments
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(IReadOnlyList<SegmentUpdate> updates, CancellationToken cancellationToken)
    {
        // 学習メモ: ここでは AsNoTracking を付けない。EF Core に追跡させると、変えた項目を自動で UPDATE 文にしてくれる。
        var segments = await dbContext.Segments.ToDictionaryAsync(s => s.Id, cancellationToken);

        // The request has no duplicate Ids, so an equal count means that every session is present.
        if (updates.Count != segments.Count || updates.Any(update => !segments.ContainsKey(update.Id)))
        {
            return false;
        }

        foreach (var update in updates)
        {
            var segment = segments[update.Id];
            segment.Name = update.Name;
            segment.StartedAt = update.StartedAt;
            segment.EndedAt = update.EndedAt;
        }

        // 学習メモ: SaveChangesAsync は1回の呼び出しを1つのトランザクションで実行する。一部の行だけ保存されることはない。
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
