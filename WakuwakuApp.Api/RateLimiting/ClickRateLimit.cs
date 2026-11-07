using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace WakuwakuApp.Api.RateLimiting;

/// <summary>
/// The "ClickRateLimit" section of appsettings.json.
/// </summary>
public class ClickRateLimitOptions
{
    public const string SectionName = "ClickRateLimit";

    // The number of clicks that one IP address can send in each window.
    [Range(1, 1_000_000)]
    public int PermitLimit { get; set; } = 30;

    [Range(1, 3_600)]
    public int WindowSeconds { get; set; } = 1;
}

/// <summary>
/// Limits how many clicks one IP address can send, and returns 429 when there are too many.
/// </summary>
// 学習メモ: AWS 版では WAF がこの役目をしていた。ここでは ASP.NET Core に入っているレート制限の仕組みを使う。
// 数える単位は ClientId ではなく IP アドレスにした。ClientId はブラウザが作る値なので、毎回変えて送れば制限を逃れられる(ADR-0008)。
public static class ClickRateLimit
{
    public const string PolicyName = "clicks";

    public static IServiceCollection AddClickRateLimit(this IServiceCollection services)
    {
        services.AddOptions<ClickRateLimitOptions>()
            .BindConfiguration(ClickRateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            // 学習メモ: 既定では断ったときに 503(サーバーが使えない)を返す。原因はサーバーではなく送りすぎなので 429 にする。
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                // Tells the client how many seconds to wait, when the limiter knows it.
                // 学習メモ: 固定ウィンドウが返す RetryAfter は窓の残り時間ではなく、いつも窓の長さそのもの(既定1秒)。
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }
                return ValueTask.CompletedTask;
            };

            // 学習メモ: パーティションは「別々に数える入れ物」。IP アドレスごとに1つの数え役(FixedWindowRateLimiter)ができる。
            // 固定ウィンドウは、決まった時間(既定1秒)ごとに回数を数え直す一番単純な方式。
            // しばらく(約10秒)来ない IP の入れ物は、仕組みの側で自動的に片付けられる。短い時間に大量の別 IP が来れば、その間は入れ物が増える。
            options.AddPolicy(PolicyName, httpContext =>
            {
                var limit = httpContext.RequestServices.GetRequiredService<IOptions<ClickRateLimitOptions>>().Value;
                var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(ipAddress, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limit.PermitLimit,
                    Window = TimeSpan.FromSeconds(limit.WindowSeconds),
                    // 学習メモ: QueueLimit が 0 なら、超えた分は待たせずにすぐ断る。待たせると、その間サーバーが接続を抱え続ける。
                    QueueLimit = 0
                });
            });
        });

        return services;
    }
}
