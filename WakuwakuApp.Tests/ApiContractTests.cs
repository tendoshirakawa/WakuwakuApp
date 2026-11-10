using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.RateLimiting;
using WakuwakuApp.Api.Repositories;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

/// <summary>
/// Checks the settings checked at startup, and the JSON names that app.js and graph.js read.
/// </summary>
public class ApiContractTests
{
    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IClickRepository>();
                services.AddSingleton<IClickRepository>(new FakeClickRepository { TotalClicks = 250 });
            });
        });
    }

    // 学習メモ: ValidateOnStart があるので、設定の誤りは最初のリクエストではなく起動の時点で例外になる。
    // 起動のときに呼ばれるのは IStartupValidator。アプリ全体を起動して確かめる書き方では、GitHub Actions で1回だけ
    // OptionsValidationException ではなく ObjectDisposedException になった(手元では15回とも成功)。
    // 原因は確かめていないが、起動に失敗した後の片付けとの順番の問題と考えている。
    // そこで Program.cs と同じ登録のメソッドだけを使い、起動時の検証を直接呼んでいる。
    // Program.cs がこのメソッドを呼んでいることまでは確かめていない(ClickRateLimitTests が設定を変えて動くことで間接的に分かる)。
    [Theory]
    [InlineData("Balloon:ClicksPerBurst")]
    [InlineData("ClickRateLimit:PermitLimit")]
    [InlineData("ClickRateLimit:WindowSeconds")]
    public void The_startup_check_fails_with_a_zero_setting(string key)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = "0" })
            .Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddBalloonOptions()
            .AddClickRateLimit();
        using var provider = services.BuildServiceProvider();

        var validator = provider.GetRequiredService<IStartupValidator>();

        var exception = Assert.Throws<OptionsValidationException>(validator.Validate);
        Assert.Contains(key.Split(':')[1], exception.Message);
    }

    [Fact]
    public void The_settings_in_appsettings_pass_the_startup_check()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddBalloonOptions()
            .AddClickRateLimit();
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
    }

    // 学習メモ: C# のプロパティ名は TotalClicks だが、JSON では totalClicks(先頭が小文字)になる。ASP.NET Core の既定の変換。
    // app.js は state.totalClicks のように読むので、名前が変わると画面が黙って壊れる。C# のテストだけでは気づけないので、ここで固定する。
    [Fact]
    public async Task The_balloon_json_has_the_names_the_page_reads()
    {
        using var factory = CreateFactory();

        var json = await factory.CreateClient().GetStringAsync("/api/balloon");

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(250, root.GetProperty("totalClicks").GetInt64());
        Assert.Equal(100, root.GetProperty("clicksPerBurst").GetInt32());
        Assert.Equal(2, root.GetProperty("popCount").GetInt64());
        Assert.Equal(50, root.GetProperty("progress").GetInt64());
    }

    // 学習メモ: graph.js は ?from=...&to=... を付けて呼ぶ。名前を間違えても C# のテストでは気づけないので、URL から通して確かめる。
    // Service を偽物に替えているので、DB には触らない。
    [Fact]
    public async Task The_stats_range_in_the_url_reaches_the_service()
    {
        var stats = new RecordingStatsService();
        using var factory = CreateFactoryWith(stats);

        var response = await factory.CreateClient()
            .GetAsync("/api/stats?from=2026-11-10T13:00:00.000Z&to=2026-11-10T15:00:00.000Z");

        response.EnsureSuccessStatusCode();
        Assert.Equal(new DateTime(2026, 11, 10, 13, 0, 0, DateTimeKind.Utc), stats.RequestedFrom);
        Assert.Equal(new DateTime(2026, 11, 10, 15, 0, 0, DateTimeKind.Utc), stats.RequestedTo);
        Assert.Equal(DateTimeKind.Utc, stats.RequestedFrom?.Kind);
    }

    // "+" means a space in a URL, so the offset is written as %2B.
    [Fact]
    public async Task A_stats_range_with_a_time_zone_reaches_the_service_in_utc()
    {
        var stats = new RecordingStatsService();
        using var factory = CreateFactoryWith(stats);

        var response = await factory.CreateClient()
            .GetAsync("/api/stats?from=2026-11-10T22:00:00%2B09:00&to=2026-11-11T00:00:00%2B09:00");

        response.EnsureSuccessStatusCode();
        Assert.Equal(new DateTime(2026, 11, 10, 13, 0, 0, DateTimeKind.Utc), stats.RequestedFrom);
        Assert.Equal(new DateTime(2026, 11, 10, 15, 0, 0, DateTimeKind.Utc), stats.RequestedTo);
    }

    [Fact]
    public async Task Stats_without_a_range_use_the_saved_one()
    {
        var stats = new RecordingStatsService();
        using var factory = CreateFactoryWith(stats);

        var response = await factory.CreateClient().GetAsync("/api/stats");

        response.EnsureSuccessStatusCode();
        Assert.True(stats.WasCalledWithoutRange);
    }

    [Theory]
    [InlineData("/api/stats?from=2026-11-10T13:00:00Z")]
    [InlineData("/api/stats?from=2026-11-10T15:00:00Z&to=2026-11-10T13:00:00Z")]
    [InlineData("/api/stats?from=2026-11-10T13:00:00Z&to=2026-11-12T13:00:00Z")]
    [InlineData("/api/stats?from=yesterday&to=2026-11-10T13:00:00Z")]
    public async Task A_bad_stats_range_is_rejected(string url)
    {
        var stats = new RecordingStatsService();
        using var factory = CreateFactoryWith(stats);

        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(stats.WasCalled);
    }

    private static WebApplicationFactory<Program> CreateFactoryWith(IStatsService statsService)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IStatsService>();
                services.AddSingleton(statsService);
            });
        });
    }

    // Remembers how the controller called it, and returns an empty graph.
    private sealed class RecordingStatsService : IStatsService
    {
        public bool WasCalled { get; private set; }
        public bool WasCalledWithoutRange { get; private set; }
        public DateTime? RequestedFrom { get; private set; }
        public DateTime? RequestedTo { get; private set; }

        public Task<ClickStats> GetAsync(CancellationToken cancellationToken)
        {
            WasCalled = true;
            WasCalledWithoutRange = true;
            return Task.FromResult(Empty());
        }

        public Task<ClickStats> GetAsync(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            WasCalled = true;
            RequestedFrom = from;
            RequestedTo = to;
            return Task.FromResult(Empty());
        }

        private static ClickStats Empty() => new(DateTime.UnixEpoch, DateTime.UnixEpoch, [], null);
    }
}
