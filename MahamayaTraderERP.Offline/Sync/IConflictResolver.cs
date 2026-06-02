using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>The outcome of resolving a conflict between a local and an incoming change.</summary>
public enum ConflictResolution
{
    /// <summary>Apply the incoming (server) change, overwriting the local entity.</summary>
    AcceptRemote,

    /// <summary>Keep the local entity and discard the incoming change.</summary>
    KeepLocal
}

/// <summary>Decides which side wins when an incoming change conflicts with local state.</summary>
public interface IConflictResolver
{
    /// <summary>
    /// Resolves a conflict for an entity that exists locally and has an incoming change.
    /// </summary>
    /// <param name="local">The current local entity.</param>
    /// <param name="incoming">The incoming change from the server.</param>
    ConflictResolution Resolve(AuditableEntity local, ChangeEnvelope incoming);
}

/// <summary>
/// Last-write-wins resolution based on modification time, falling back to the
/// higher version when timestamps are equal. This is the default strategy.
/// </summary>
public sealed class LastWriteWinsConflictResolver : IConflictResolver
{
    /// <inheritdoc />
    public ConflictResolution Resolve(AuditableEntity local, ChangeEnvelope incoming)
    {
        DateTimeOffset localTime = local.UpdatedAt ?? local.CreatedAt;

        if (incoming.ModifiedAtUtc > localTime)
        {
            return ConflictResolution.AcceptRemote;
        }

        if (incoming.ModifiedAtUtc < localTime)
        {
            return ConflictResolution.KeepLocal;
        }

        return incoming.Version > local.Version
            ? ConflictResolution.AcceptRemote
            : ConflictResolution.KeepLocal;
    }
}
