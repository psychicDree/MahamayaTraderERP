namespace MahamayaTraderERP.Offline.Sync;

/// <summary>Tunable options for the synchronization engine and scheduler.</summary>
public sealed class SyncOptions
{
    /// <summary>The base address of the server API (e.g. https://erp.example.com/).</summary>
    public string ApiBaseUrl { get; set; } = "http://localhost:5000/";

    /// <summary>The maximum number of upload attempts before an outbox entry is parked.</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>The maximum number of changes uploaded per push.</summary>
    public int PushBatchSize { get; set; } = 100;

    /// <summary>The interval at which the scheduler triggers automatic synchronization.</summary>
    public TimeSpan AutoSyncInterval { get; set; } = TimeSpan.FromMinutes(5);
}
