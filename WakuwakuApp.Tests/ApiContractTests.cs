using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Tests;

/// <summary>
/// Checks things that only show up when the whole app runs: the settings checked at startup,
/// and the JSON names that app.js and graph.js read.
/// </summary>
public class ApiContractTests
{
    private static WebApplicationFactory<Program> CreateFactory(Action<IWebHostBuilder>? configure = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IClickRepository>();
                services.AddSingleton<IClickRepository>(new FakeClickRepository { TotalClicks = 250 });
            });
            configure?.Invoke(builder);
        });
    }

    // 学習メモ: ValidateOnStart があるので、設定の誤りは最初のリクエストではなく起動の時点で例外になる。
    // CreateClient がアプリを起動するので、ここで例外が出ることを確かめている。
    [Theory]
    [InlineData("Balloon:ClicksPerBurst")]
    [InlineData("ClickRateLimit:PermitLimit")]
    [InlineData("ClickRateLimit:WindowSeconds")]
    public void The_app_does_not_start_with_a_zero_setting(string key)
    {
        using var factory = CreateFactory(builder => builder.UseSetting(key, "0"));

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.IsType<OptionsValidationException>(exception.GetBaseException());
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
}
