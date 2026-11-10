using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
using WakuwakuApp.Api.RateLimiting;
using WakuwakuApp.Api.Realtime;
using WakuwakuApp.Api.Repositories;
using WakuwakuApp.Api.Services;

// The app starts here. This file connects the parts of the app together.
// 学習メモ: サーバーを立てる行は、この CreateBuilder と、一番下の app.Run の2つ。
// CreateBuilder は、ASP.NET Core に入っている Web サーバー(Kestrel)を使う準備をする。Kestrel はどこにも書かなくても既定で選ばれる。
// Kestrel が使えるのは、.csproj の1行目が Sdk="Microsoft.NET.Sdk.Web" だから。この SDK は ASP.NET Core 一式(Microsoft.AspNetCore.App)を自動で参照する。
// SignalR、レート制限、静的ファイルの配信もその中に入っていて、NuGet で足さなくてよい。OpenApi と EF Core は入っていないので、.csproj で足している。
// どのポートで待つかは、Properties\launchSettings.json の applicationUrl で決まる。Visual Studio や dotnet run が、その値を環境変数 ASPNETCORE_URLS としてアプリに渡す。
// 「https」のプロファイルは 7121(HTTPS)と 5152(HTTP)の2つ、「http」のプロファイルは 5152 だけを開く。番号はプロジェクトを作ったときにランダムに決まったもの。
// 何も指定がなければ http://localhost:5000 で待つ。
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

builder.Services.AddBalloonOptions();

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

// 学習メモ: HTTP で来たリクエストに「HTTPS の URL へ行って」と返す(307、リダイレクト)。ブラウザが頼み直すので、アドレス欄が 5152 から 7121 に変わる。
// 「http」のプロファイルで起動したときは HTTPS のポートがないので、移さずにそのまま処理する。
app.UseHttpsRedirection();

// Serve the page and script in the wwwroot folder. "/" opens index.html.
// 学習メモ: UseDefaultFiles は、URL がフォルダ("/" など)なら index.html などがあるか調べ、あれば URL を "/index.html" に書き換える。ファイルは返さない。
// 書き換えはサーバーの中だけで起きる(リライト)。ブラウザは知らないので、アドレス欄は "/" のまま。上の UseHttpsRedirection(リダイレクト)とはここが違う。
// UseStaticFiles は、URL と同じ名前のファイルが wwwroot にあれば、そのまま返す。graph.html も app.js も同じ扱いで、特別な設定はない。
// 見つからなければ何もせず次へ回すので、/api/... は下の Controller に届く。
// UseDefaultFiles を先に書く。逆にすると、書き換える前に UseStaticFiles を通ってしまい、"/" が 404 になる。
// Chart.js と SignalR のブラウザ用の部品は、ここを通らない。HTML の script タグで、ブラウザが CDN から直接読み込む。
app.UseDefaultFiles();
app.UseStaticFiles();

// 学習メモ: UseRateLimiter は、どのメソッドに届くかが決まった後(UseRouting の後)に置く。
// そうしないと [EnableRateLimiting] が付いているかを判断できない。静的ファイルは上で返すので、ここでは数えない。
app.UseRouting();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<WakuwakuHub>("/hubs/wakuwaku");

// 学習メモ: ここで Kestrel がポートを開き、リクエストを待ち始める。ログの "Now listening on: ..." はこのときに出る。
// ポートが開いているのは、このプログラムが動いている間だけ。既定の設定では、ブラウザのタブを閉じても止まらない。
// (Visual Studio の「ブラウザー ウィンドウを閉じたときにデバッガーを停止する」をオンにすると、閉じたときに止まる)
// Visual Studio の停止ボタン、コンソールでの Ctrl+C、プロセスの終了で止まり、ポートも閉じる。
// アプリが動いている間は、bin の exe が使用中になるので、Debug のビルドやテストが失敗する。そのときは -c Release で試す。
app.Run();
