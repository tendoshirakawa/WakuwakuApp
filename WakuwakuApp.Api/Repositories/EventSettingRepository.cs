using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// The SQL Server version of the settings repository, using Entity Framework Core.
/// </summary>
public class EventSettingRepository(AppDbContext dbContext) : IEventSettingRepository
{
    public Task<EventSetting> GetAsync(CancellationToken cancellationToken)
    {
        // The seed data in AppDbContext creates this row, so Single always finds it.
        return dbContext.EventSettings
            .AsNoTracking()
            .SingleAsync(s => s.Id == EventSetting.SingleRowId, cancellationToken);
    }

    public Task SaveGraphRangeAsync(DateTime startAt, DateTime endAt, CancellationToken cancellationToken)
    {
        // 学習メモ: ExecuteUpdateAsync は読み込まずに UPDATE 文を1回だけ送る。SaveChangesAsync は不要。
        return dbContext.EventSettings
            .Where(s => s.Id == EventSetting.SingleRowId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(s => s.GraphStartAt, startAt)
                    .SetProperty(s => s.GraphEndAt, endAt),
                cancellationToken);
    }

    public Task SaveViewerCountAsync(int viewerCount, CancellationToken cancellationToken)
    {
        return dbContext.EventSettings
            .Where(s => s.Id == EventSetting.SingleRowId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(s => s.ViewerCount, viewerCount),
                cancellationToken);
    }
}
