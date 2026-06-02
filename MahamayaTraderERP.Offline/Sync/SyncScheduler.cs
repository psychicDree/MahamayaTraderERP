using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>
/// Drives automatic synchronization on a timer and on connectivity restoration.
/// Each run executes in its own DI scope so it gets a fresh <see cref="ISyncEngine"/>
/// and <see cref="MahamayaTraderERP.Offline.Persistence.LocalDbContext"/>.
/// </summary>
public sealed class SyncScheduler : IAsyncDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConnectivityService _connectivity;
    private readonly SyncOptions _options;
    private readonly ILogger<SyncScheduler> _logger;

    private CancellationTokenSource? _cts;
    private Task? _loop;

    /// <summary>Initializes a new instance of the <see cref="SyncScheduler"/> class.</summary>
    public SyncScheduler(
        IServiceScopeFactory scopeFactory,
        IConnectivityService connectivity,
        IOptions<SyncOptions> options,
        ILogger<SyncScheduler> logger)
    {
        _scopeFactory = scopeFactory;
        _connectivity = connectivity;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Starts periodic automatic synchronization. Idempotent.</summary>
    public void Start()
    {
        if (_loop is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _connectivity.ConnectivityChanged += OnConnectivityChanged;
        _loop = RunLoopAsync(_cts.Token);
    }

    /// <summary>Triggers a synchronization pass immediately.</summary>
    public async Task<SyncResult> TriggerAsync(CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        var engine = scope.ServiceProvider.GetRequiredService<ISyncEngine>();
        return await engine.SynchronizeAsync(cancellationToken);
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(_options.AutoSyncInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (!_connectivity.IsOnline)
                {
                    continue;
                }

                try
                {
                    await TriggerAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Scheduled synchronization pass failed.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private void OnConnectivityChanged(bool isOnline)
    {
        if (!isOnline || _cts is null)
        {
            return;
        }

        // Connectivity restored: kick off a pass without waiting for the next tick.
        _ = TriggerAsync(_cts.Token);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _connectivity.ConnectivityChanged -= OnConnectivityChanged;

        if (_cts is not null)
        {
            await _cts.CancelAsync();
        }

        if (_loop is not null)
        {
            try
            {
                await _loop;
            }
            catch (OperationCanceledException)
            {
                // Expected.
            }
        }

        _cts?.Dispose();
    }
}
