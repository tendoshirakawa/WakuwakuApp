using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Data;

/// <summary>
/// The app's gateway to the database through Entity Framework Core.
/// Each DbSet below is a table.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Click> Clicks => Set<Click>();

    // Sets the table rules that cannot be worked out from the model classes alone.
    // After changing these rules, add a new migration to update the database.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Session>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(100);

            // A fixed session until W-03 adds session creation.
            entity.HasData(new Session
            {
                Id = 1,
                Name = "デモセッション",
                StartedAt = new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc)
            });
        });

        modelBuilder.Entity<Click>(entity =>
        {
            // The database only accepts clicks for a session that exists.
            entity.HasOne<Session>()
                .WithMany()
                .HasForeignKey(c => c.SessionId);

            // Makes it fast to find one session's clicks in a time range for the graphs.
            entity.HasIndex(c => new { c.SessionId, c.ClickedAt });
        });
    }
}
