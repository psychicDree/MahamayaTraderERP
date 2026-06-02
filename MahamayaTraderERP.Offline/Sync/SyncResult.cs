namespace MahamayaTraderERP.Offline.Sync;

/// <summary>A summary of a single synchronization pass.</summary>
public sealed class SyncResult
{
    /// <summary>Gets the number of local changes successfully uploaded.</summary>
    public int Pushed { get; init; }

    /// <summary>Gets the number of server changes applied locally.</summary>
    public int Pulled { get; init; }

    /// <summary>Gets the number of conflicts detected during the pass.</summary>
    public int Conflicts { get; init; }

    /// <summary>Gets the number of outbox entries that failed to upload.</summary>
    public int Failed { get; init; }

    /// <summary>Gets the status the engine settled on after the pass.</summary>
    public SyncStatus Status { get; init; }

    /// <summary>Gets any error messages collected during the pass.</summary>
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    /// <summary>Gets a value indicating whether the pass completed without errors.</summary>
    public bool IsSuccess => Errors.Count == 0 && Status != SyncStatus.SyncFailed;
}
