namespace MahamayaTraderERP.Offline.Sync;

/// <summary>The current state of the synchronization subsystem.</summary>
public enum SyncStatus
{
    /// <summary>Connected to the server and idle.</summary>
    Online,

    /// <summary>No connectivity; operating against the local store only.</summary>
    Offline,

    /// <summary>A synchronization pass is currently running.</summary>
    Synchronizing,

    /// <summary>The most recent synchronization attempt failed.</summary>
    SyncFailed
}
