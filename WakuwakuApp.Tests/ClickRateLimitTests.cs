using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

/// <summary>
/// Starts the whole app in memory and sends real HTTP requests to POST /api/clicks.
/// The click service is replaced, so no database is needed.
/// </summary>
// 学習メモ: WebApplicationFactory は Program.cs をそのまま動かし、ネットワークを使わずにメモリの中でリクエストを送る。
// レート制限や [ApiController] の 400 は ASP.NET Core の仕組みの中で動くので、Service の単体テストでは確かめられない。
public class ClickRateLimitTests : IDisposable
{
    private readonly FakeClickService clickService = new();
    private readonly WebApplicationFactory<Program> factory;

    public ClickRateLimitTests()
    {
        factory = CreateFactory(IPAddress.Loopback);
    }

    // remoteAddress is the address that the request seems to come from, before X-Forwarded-For is read.
    private WebApplicationFactory<Program> CreateFactory(IPAddress remoteAddress)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // 学習メモ: 窓を1時間にしておけば、テストの途中で回数が数え直されることがなく、結果が毎回同じになる。
            builder.UseSetting("ClickRateLimit:PermitLimit", "2");
            builder.UseSetting("ClickRateLimit:WindowSeconds", "3600");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IClickService>();
                services.AddSingleton<IClickService>(clickService);
                services.AddTransient<IStartupFilter>(_ => new RemoteAddressStartupFilter(remoteAddress));
            });
        });
    }

    public void Dispose() => factory.Dispose();

    private static Task<HttpResponseMessage> PostClickAsync(HttpClient client, Guid clientId, string? forwardedFor = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/clicks")
        {
            Content = JsonContent.Create(new { clientId })
        };
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }
        return client.SendAsync(request);
    }

    [Fact]
    public async Task Clicks_over_the_limit_get_429_and_are_not_saved()
    {
        var client = factory.CreateClient();

        var first = await PostClickAsync(client, Guid.NewGuid());
        var second = await PostClickAsync(client, Guid.NewGuid());
        var third = await PostClickAsync(client, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.NotNull(third.Headers.RetryAfter);
        Assert.Equal(2, clickService.Count);
    }

    // Through the tunnel, every request comes from cloudflared on this PC, and the real IP is in X-Forwarded-For.
    [Fact]
    public async Task Each_forwarded_ip_address_has_its_own_limit()
    {
        var client = factory.CreateClient();

        await PostClickAsync(client, Guid.NewGuid(), "203.0.113.1");
        await PostClickAsync(client, Guid.NewGuid(), "203.0.113.1");
        var sameAddress = await PostClickAsync(client, Guid.NewGuid(), "203.0.113.1");
        var otherAddress = await PostClickAsync(client, Guid.NewGuid(), "203.0.113.2");

        Assert.Equal(HttpStatusCode.TooManyRequests, sameAddress.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, otherAddress.StatusCode);
    }

    // A user who writes the header before the tunnel gets "their value, real IP". Only the last value is used.
    [Fact]
    public async Task Only_the_last_forwarded_address_is_used()
    {
        var client = factory.CreateClient();

        await PostClickAsync(client, Guid.NewGuid(), "198.51.100.1, 203.0.113.1");
        await PostClickAsync(client, Guid.NewGuid(), "198.51.100.2, 203.0.113.1");
        var changedFirstValue = await PostClickAsync(client, Guid.NewGuid(), "198.51.100.3, 203.0.113.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, changedFirstValue.StatusCode);
    }

    // Someone who connects directly, not through cloudflared on this PC, cannot change their IP with the header.
    [Fact]
    public async Task The_header_is_ignored_when_the_connection_is_not_from_this_pc()
    {
        using var directFactory = CreateFactory(IPAddress.Parse("198.51.100.9"));
        var client = directFactory.CreateClient();

        await PostClickAsync(client, Guid.NewGuid(), "203.0.113.1");
        await PostClickAsync(client, Guid.NewGuid(), "203.0.113.2");
        var third = await PostClickAsync(client, Guid.NewGuid(), "203.0.113.3");

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    [Fact]
    public async Task An_all_zero_client_id_gets_400()
    {
        var response = await PostClickAsync(factory.CreateClient(), Guid.Empty);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, clickService.Count);
    }

    // Other endpoints are not limited. The OpenAPI document is used because it needs no database.
    [Fact]
    public async Task Other_endpoints_are_not_limited()
    {
        var client = factory.CreateClient();
        for (var i = 0; i < 3; i++)
        {
            await PostClickAsync(client, Guid.NewGuid());
        }

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private class FakeClickService : IClickService
    {
        private int count;

        public int Count => Volatile.Read(ref count);

        public Task RecordAsync(Guid clientId, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref count);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// The test server has no network connection, so this sets the address each request seems to come from.
    /// Loopback means that cloudflared on this PC sent it.
    /// </summary>
    private class RemoteAddressStartupFilter(IPAddress remoteAddress) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = remoteAddress;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
