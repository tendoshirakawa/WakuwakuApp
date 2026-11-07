using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Tests;

/// <summary>
/// Runs the real SQL on LocalDB. Each test class instance creates its own database and deletes it afterwards.
/// </summary>
// 学習メモ: これは偽物を使わない統合テスト。DATEDIFF や境界の条件は SQL Server の中で動くので、本物の DB でないと確かめられない。
// IAsyncLifetime は xUnit の仕組みで、各テストの前に InitializeAsync、後に DisposeAsync を呼ぶ。
public class RepositoryTests : IAsyncLifetime
{
    private static readonly DateTime From = new(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = From.AddMinutes(2);

    private readonly AppDbContext dbContext = new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(
                $@"Server=(localdb)\MSSQLLocalDB;Database=WakuwakuApp_Test_{Guid.NewGuid():N};Trusted_Connection=True")
            .Options);

    public Task InitializeAsync() => dbContext.Database.EnsureCreatedAsync();

    public async Task DisposeAsync()
    {
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.DisposeAsync();
    }

    private async Task AddClicksAsync(params DateTime[] times)
    {
        dbContext.Clicks.AddRange(times.Select(time => new Click { ClientId = Guid.NewGuid(), ClickedAt = time }));
        await dbContext.SaveChangesAsync();
    }

    [Fact]
    public async Task Clicks_are_counted_by_minute_and_the_range_excludes_its_end()
    {
        await AddClicksAsync(
            From.AddMilliseconds(-100), // Before the range.
            From,                       // The first moment of minute 0.
            From.AddSeconds(59.9),      // The last moment of minute 0.
            From.AddMinutes(1),         // The first moment of minute 1.
            To);                        // The end of the range is not included.
        var repository = new ClickRepository(dbContext);

        var counts = await repository.GetCountsPerMinuteAsync(From, To, CancellationToken.None);

        Assert.Equal(
            [new MinuteOffsetCount(0, 2), new MinuteOffsetCount(1, 1)],
            counts.OrderBy(c => c.MinuteOffset));
    }

    [Fact]
    public async Task Times_read_from_the_database_are_marked_as_utc()
    {
        await AddClicksAsync(From);
        var repository = new EventSettingRepository(dbContext);
        await repository.SaveGraphRangeAsync(From, To, CancellationToken.None);

        var click = await dbContext.Clicks.AsNoTracking().SingleAsync();
        var setting = await repository.GetAsync(CancellationToken.None);

        Assert.Equal(DateTimeKind.Utc, click.ClickedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, setting.GraphStartAt!.Value.Kind);
    }

    [Fact]
    public async Task Count_returns_the_number_of_saved_clicks()
    {
        await AddClicksAsync(From, From.AddMinutes(1), To);

        var total = await new ClickRepository(dbContext).CountAsync(CancellationToken.None);

        Assert.Equal(3, total);
    }

    [Fact]
    public async Task Saving_the_viewers_keeps_the_graph_range()
    {
        var repository = new EventSettingRepository(dbContext);
        await repository.SaveGraphRangeAsync(From, To, CancellationToken.None);

        await repository.SaveViewerCountAsync(309, CancellationToken.None);

        var setting = await repository.GetAsync(CancellationToken.None);
        Assert.Equal(309, setting.ViewerCount);
        Assert.Equal(From, setting.GraphStartAt);
    }

    [Fact]
    public async Task Saving_the_graph_range_keeps_the_viewers()
    {
        var repository = new EventSettingRepository(dbContext);
        await repository.SaveViewerCountAsync(309, CancellationToken.None);

        await repository.SaveGraphRangeAsync(From, To, CancellationToken.None);

        var setting = await repository.GetAsync(CancellationToken.None);
        Assert.Equal(309, setting.ViewerCount);
    }

    [Fact]
    public async Task The_seed_data_has_four_sessions_with_no_times()
    {
        var segments = await new SegmentRepository(dbContext).GetAllAsync(CancellationToken.None);

        Assert.Equal([1, 2, 3, 4], segments.Select(s => s.Id));
        Assert.All(segments, segment => Assert.Null(segment.StartedAt));
    }

    [Fact]
    public async Task Saving_sessions_changes_the_database()
    {
        var repository = new SegmentRepository(dbContext);

        var isSaved = await repository.UpdateAsync(
            [
                new SegmentUpdate(1, "First", null, null),
                new SegmentUpdate(2, "Azbil", From, To),
                new SegmentUpdate(3, "Third", null, null),
                new SegmentUpdate(4, "Fourth", null, null)
            ],
            CancellationToken.None);

        var saved = (await repository.GetAllAsync(CancellationToken.None)).Single(s => s.Id == 2);
        Assert.True(isSaved);
        Assert.Equal("Azbil", saved.Name);
        Assert.Equal(From, saved.StartedAt);
        Assert.Equal(DateTimeKind.Utc, saved.EndedAt!.Value.Kind);
    }

    [Fact]
    public async Task An_unknown_session_saves_nothing()
    {
        var repository = new SegmentRepository(dbContext);

        var isSaved = await repository.UpdateAsync(
            [
                new SegmentUpdate(1, "Changed", null, null),
                new SegmentUpdate(2, "Second", null, null),
                new SegmentUpdate(3, "Third", null, null),
                new SegmentUpdate(99, "Unknown", null, null)
            ],
            CancellationToken.None);

        var first = (await repository.GetAllAsync(CancellationToken.None)).First();
        Assert.False(isSaved);
        Assert.Equal("セッション1", first.Name);
    }

    [Fact]
    public async Task Saving_only_some_sessions_saves_nothing()
    {
        var repository = new SegmentRepository(dbContext);

        var isSaved = await repository.UpdateAsync(
            [new SegmentUpdate(1, "Changed", From, To)],
            CancellationToken.None);

        var first = (await repository.GetAllAsync(CancellationToken.None)).First();
        Assert.False(isSaved);
        Assert.Equal("セッション1", first.Name);
    }
}
