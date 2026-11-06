using Microsoft.EntityFrameworkCore;
using WakuwakuApp.Api.Data;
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

var app = builder.Build();

// Configure the HTTP request pipeline. The steps below run in this order.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Serve the page and script in the wwwroot folder. "/" opens index.html.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapHub<WakuwakuHub>("/hubs/wakuwaku");

app.Run();
