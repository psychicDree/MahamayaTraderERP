using MahamayaTraderERP.Application.Synchronization;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>The delivery state of an outbox entry.</summary>
public enum OutboxEntryState
{
    /// <summary>Awaiting upload to the server.</summary>
    Pending,

    /// <summary>Successfully delivered to the server.</summary>
    Sent,

    /// <summary>Delivery failed; eligible for retry until the attempt cap is reached.</summary>
    Failed
}

/// <summary>
/// A local-only record of a change made while offline, queued for upload to the
/// server. Forms the "outbox" half of the store-and-forward synchronization model.
/// </summary>
public class OutboxEntry
{
    /// <summary>Gets or sets the unique identifier of this outbox entry.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the simple name of the changed entity's type (e.g. "Product").</summary>
    public required string EntityType { get; set; }

    /// <summary>Gets or sets the identifier of the changed entity.</summary>
    public Guid EntityId { get; set; }

    /// <summary>Gets or sets the kind of change.</summary>
    public SyncOperation Operation { get; set; }

    /// <summary>Gets or sets the JSON snapshot of the entity's scalar values at change time.</summary>
    public required string PayloadJson { get; set; }

    /// <summary>Gets or sets the entity version this change produced.</summary>
    public long Version { get; set; }

    /// <summary>Gets or sets the device on which the change originated.</summary>
    public required string DeviceId { get; set; }

    /// <summary>Gets or sets the UTC instant the change was recorded.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Gets or sets the number of upload attempts made so far.</summary>
    public int Attempts { get; set; }

    /// <summary>Gets or sets the error from the most recent failed attempt, if any.</summary>
    public string? LastError { get; set; }

    /// <summary>Gets or sets the current delivery state.</summary>
    public OutboxEntryState State { get; set; } = OutboxEntryState.Pending;
}
