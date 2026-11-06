using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Data;

/// <summary>
/// The app's gateway to the database through Entity Framework Core.
/// Each DbSet below is a table.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Click> Clicks => Set<Click>();

    // Sets the table rules that cannot be worked out from the model classes alone.
    // After changing these rules, add a new migration to update the database.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Click>(entity =>
        {
            // Makes it fast to find the clicks in a time range for the graphs.
            // 学習メモ: インデックスは本の索引のようなもの。グラフは時刻の範囲で検索するので ClickedAt に作る。
            entity.HasIndex(c => c.ClickedAt);
        });
    }
}
