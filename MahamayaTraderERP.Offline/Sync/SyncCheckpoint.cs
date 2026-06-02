namespace MahamayaTraderERP.Offline.Sync;

/// <summary>
/// Persists the high-water mark of the last successful pull so that subsequent
/// pulls only request changes the device has not yet seen. A single row is kept.
/// </summary>
public class SyncCheckpoint
{
    /// <summary>The fixed primary key of the singleton checkpoint row.</summary>
    public const int SingletonId = 1;

    /// <summary>Gets or sets the primary key (always <see cref="SingletonId"/>).</summary>
    public int Id { get; set; } = SingletonId;

    /// <summary>Gets or sets the server timestamp up to which changes have been pulled.</summary>
    public DateTimeOffset? LastPulledAtUtc { get; set; }
}
