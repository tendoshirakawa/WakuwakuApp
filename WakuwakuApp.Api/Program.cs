using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.RateLimiting;
using WakuwakuApp.Api.Realtime;
using WakuwakuApp.Api.Repositories;
using WakuwakuApp.Api.Services;

// The app starts here. This file connects the parts of the app together.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSignalR();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Dependency injection: tells the app which object to use for each dependency.
// AddSingleton shares one instance. TimeProvider has no state, so this is safe.
builder.Services.AddSingleton(TimeProvider.System);

// 学習メモ: AddScoped<IClickService, ClickService>() は「IClickService が必要なら ClickService を渡す」という登録。
// リクエストが来ると、ASP.NET Core がこの登録を見て ClickRepository → ClickService → ClicksController の順に作って渡す。
// AddScoped creates a new instance for each HTTP request.
builder.Services.AddScoped<IClickRepository, ClickRepository>();
builder.Services.AddScoped<IClickService, ClickService>();
builder.Services.AddScoped<IEventSettingRepository, EventSettingRepository>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddScoped<ISegmentRepository, SegmentRepository>();
builder.Services.AddScoped<ISegmentService, SegmentService>();
builder.Services.AddScoped<IStatsService, StatsService>();
builder.Services.AddScoped<IBalloonService, BalloonService>();

// 学習メモ: appsettings.json の Balloon の値を BalloonOptions に読み込む。
// ValidateOnStart は起動時に値を確かめるので、0 のような設定はクリックが来る前にエラーで気づける。
builder.Services.AddOptions<BalloonOptions>()
    .BindConfiguration(BalloonOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// 学習メモ: Tracker はフラグを全リクエストで共有するので Singleton にする。Scoped だとリクエストごとに別のフラグになる。
// Notifier は状態を持たないが、Singleton の ClickChangeBroadcaster から使うので Singleton にする。
// Singleton が Scoped を使うと、開発環境の検証で起動時にエラーになる。
builder.Services.AddSingleton<IClickChangeTracker, ClickChangeTracker>();
builder.Services.AddSingleton<IGraphNotifier, SignalRGraphNotifier>();
builder.Services.AddHostedService<ClickChangeBroadcaster>();

builder.Services.AddClickRateLimit();

// 学習メモ: Cloudflare のトンネルを通すと、アプリには同じ PC の cloudflared からの接続に見えて、全員の IP が 127.0.0.1 になる。
// 本当の IP は X-Forwarded-For ヘッダーに入って届くので、それを RemoteIpAddress に入れ直す。レート制限はこの値で数える。
// 既定では、同じ PC(ループバック)からの接続のヘッダーしか信用しない。トンネルを通さず直接つないだ人がヘッダーを書いても無視される。
// トンネルを通る人がヘッダーを書いた場合は、Cloudflare がその末尾に本当の IP を足す。ForwardLimit の既定は 1 なので、末尾の1つだけを使い、
// 利用者が書いた左側の値は使わない。トンネルの中で偽装できないのはこのため(ADR-0008)。
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor);

var app = builder.Build();

// Configure the HTTP request pipeline. The steps below run in this order.
// The IP address must be fixed first, because the rate limiter below reads it.
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Serve the page and script in the wwwroot folder. "/" opens index.html.
app.UseDefaultFiles();
app.UseStaticFiles();

// 学習メモ: UseRateLimiter は、どのメソッドに届くかが決まった後(UseRouting の後)に置く。
// そうしないと [EnableRateLimiting] が付いているかを判断できない。静的ファイルは上で返すので、ここでは数えない。
app.UseRouting();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<WakuwakuHub>("/hubs/wakuwaku");

app.Run();
