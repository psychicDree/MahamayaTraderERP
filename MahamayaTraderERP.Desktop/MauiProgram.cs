using MahamayaTraderERP.Application;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Desktop.Services;
using MahamayaTraderERP.Offline;
using MahamayaTraderERP.Offline.Persistence;
using MahamayaTraderERP.Offline.Sync;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

namespace MahamayaTraderERP.Desktop;

/// <summary>Composition root for the MAUI Blazor Hybrid desktop application.</summary>
public static class MauiProgram
{
    private const string ApiBaseUrl = "https://localhost:5001/";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        builder.Services.AddMudServices();

        // Authentication / authorization.
        builder.Services.AddAuthorizationCore();
        builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
        builder.Services.AddSingleton<MauiCurrentUserService>();
        builder.Services.AddSingleton<ICurrentUserService>(sp => sp.GetRequiredService<MauiCurrentUserService>());
        builder.Services.AddSingleton<DesktopAuthService>();
        builder.Services.AddSingleton<AuthenticationStateProvider, DesktopAuthStateProvider>();
        builder.Services.AddTransient<AuthTokenHandler>();

        // "Bare" client for auth endpoints — no token handler, so refresh never recurses.
        builder.Services.AddHttpClient<IAuthApiClient, HttpAuthApiClient>(c => c.BaseAddress = new Uri(ApiBaseUrl));

        // Other platform services (registered before AddOfflineStore so they win over defaults).
        builder.Services.AddSingleton<IDeviceIdProvider>(_ =>
            new FileDeviceIdProvider(Path.Combine(FileSystem.AppDataDirectory, "device.id")));
        builder.Services.AddSingleton<IConnectivityService, MauiConnectivityService>();

        builder.Services.AddApplication();

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "mahamaya.db");
        builder.Services.AddOfflineStore($"Data Source={dbPath}", options => options.ApiBaseUrl = ApiBaseUrl);

        // Attach the bearer/auto-refresh handler to the sync client (same named client
        // configured by AddOfflineStore; this augments its handler pipeline).
        builder.Services.AddHttpClient<ISyncApiClient, HttpSyncApiClient>()
            .AddHttpMessageHandler<AuthTokenHandler>();

        MauiApp app = builder.Build();

        InitializeLocalStore(app.Services);

        return app;
    }

    private static void InitializeLocalStore(IServiceProvider services)
    {
        using IServiceScope scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LocalDbContext>();
        db.Database.EnsureCreated();

        // Begin automatic background synchronization.
        scope.ServiceProvider.GetRequiredService<SyncScheduler>().Start();
    }
}
