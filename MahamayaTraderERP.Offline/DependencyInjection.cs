using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Offline.Persistence;
using MahamayaTraderERP.Offline.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MahamayaTraderERP.Offline;

/// <summary>Registers the offline store and synchronization engine with the DI container.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds the SQLite local store, the sync engine and scheduler, and their default
    /// collaborators. The host must register an <see cref="ICurrentUserService"/>;
    /// it may override the device-id, connectivity, and conflict-resolution defaults.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="sqliteConnectionString">e.g. "Data Source=/path/to/local.db".</param>
    /// <param name="configure">Optional configuration of <see cref="SyncOptions"/>.</param>
    public static IServiceCollection AddOfflineStore(
        this IServiceCollection services,
        string sqliteConnectionString,
        Action<SyncOptions>? configure = null)
    {
        var options = new SyncOptions();
        configure?.Invoke(options);
        services.Configure<SyncOptions>(o =>
        {
            o.ApiBaseUrl = options.ApiBaseUrl;
            o.MaxAttempts = options.MaxAttempts;
            o.PushBatchSize = options.PushBatchSize;
            o.AutoSyncInterval = options.AutoSyncInterval;
        });

        services.AddDbContext<LocalDbContext>(o => o.UseSqlite(sqliteConnectionString));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<LocalDbContext>());

        // Defaults the host can override.
        services.TryAddSingleton<IConnectivityService, DefaultConnectivityService>();
        services.TryAddSingleton<IConflictResolver, LastWriteWinsConflictResolver>();
        services.TryAddSingleton<IDeviceIdProvider>(_ => new FileDeviceIdProvider(
            Path.Combine(AppContext.BaseDirectory, "device.id")));

        services.AddHttpClient<ISyncApiClient, HttpSyncApiClient>(client =>
            client.BaseAddress = new Uri(options.ApiBaseUrl));

        services.AddScoped<ISyncEngine, SyncEngine>();
        services.AddSingleton<SyncScheduler>();

        return services;
    }
}
