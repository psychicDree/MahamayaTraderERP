namespace MahamayaTraderERP.Offline.Sync;

/// <summary>Coordinates uploading local changes and downloading server changes.</summary>
public interface ISyncEngine
{
    /// <summary>Gets the current synchronization status.</summary>
    SyncStatus Status { get; }

    /// <summary>Raised whenever <see cref="Status"/> changes.</summary>
    event Action<SyncStatus>? StatusChanged;

    /// <summary>Runs a full pass: upload pending changes, then download server changes.</summary>
    Task<SyncResult> SynchronizeAsync(CancellationToken cancellationToken = default);

    /// <summary>Uploads pending outbox entries only.</summary>
    Task<SyncResult> PushAsync(CancellationToken cancellationToken = default);

    /// <summary>Downloads and applies server changes only.</summary>
    Task<SyncResult> PullAsync(CancellationToken cancellationToken = default);
}
