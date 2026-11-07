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
    public DbSet<EventSetting> EventSettings => Set<EventSetting>();
    public DbSet<Segment> Segments => Set<Segment>();

    // All times in the app are UTC, so every DateTime uses the same converter.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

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

        modelBuilder.Entity<EventSetting>(entity =>
        {
            // 学習メモ: HasData は初期データ。マイグレーションで1行が入るので、アプリは「行がない場合」を考えなくて済む。
            entity.HasData(new EventSetting { Id = EventSetting.SingleRowId });
        });

        modelBuilder.Entity<Segment>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(100);
            entity.Property(s => s.Color).HasMaxLength(7);

            // The number of sessions is fixed, so they are created here and the page only edits them.
            // There are four because the original app had four parts: three schools and Azbil.
            // 学習メモ: HasData に行を足してからマイグレーションを作ると、その行の InsertData が自動で入る(消すと DeleteData になる)。
            entity.HasData(
                new Segment { Id = 1, Name = "セッション1", Color = "#f6c945" },
                new Segment { Id = 2, Name = "セッション2", Color = "#a47be0" },
                new Segment { Id = 3, Name = "セッション3", Color = "#3f9fe0" },
                new Segment { Id = 4, Name = "セッション4", Color = "#4cb782" });
        });
    }
}
