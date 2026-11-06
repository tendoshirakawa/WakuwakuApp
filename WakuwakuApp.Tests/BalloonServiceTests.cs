using Microsoft.Extensions.Options;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

public class BalloonServiceTests
{
    private static Task<BalloonState> GetStateAsync(long totalClicks, int clicksPerBurst = 100)
    {
        var options = Options.Create(new BalloonOptions { ClicksPerBurst = clicksPerBurst });
        var service = new BalloonService(new FakeClickRepository { TotalClicks = totalClicks }, options);
        return service.GetStateAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(99, 0, 99)]
    [InlineData(100, 1, 0)]
    [InlineData(101, 1, 1)]
    [InlineData(250, 2, 50)]
    public async Task The_total_gives_the_pops_and_the_progress(long total, long popCount, int progress)
    {
        var state = await GetStateAsync(total);

        Assert.Equal(popCount, state.PopCount);
        Assert.Equal(progress, state.Progress);
    }

    [Fact]
    public async Task The_number_of_clicks_for_a_pop_comes_from_the_settings()
    {
        var state = await GetStateAsync(25, clicksPerBurst: 10);

        Assert.Equal(2, state.PopCount);
        Assert.Equal(5, state.Progress);
        Assert.Equal(10, state.ClicksPerBurst);
    }

    [Fact]
    public async Task A_total_above_the_int_range_works()
    {
        var state = await GetStateAsync(3_000_000_099);

        Assert.Equal(30_000_000, state.PopCount);
        Assert.Equal(99, state.Progress);
    }
}
