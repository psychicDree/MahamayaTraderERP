namespace MahamayaTraderERP.Application.Synchronization;

/// <summary>The kind of change captured for a syncable entity.</summary>
public enum SyncOperation
{
    /// <summary>The entity was created.</summary>
    Create,

    /// <summary>The entity was updated.</summary>
    Update,

    /// <summary>The entity was (soft) deleted.</summary>
    Delete
}

/// <summary>
/// A single entity change exchanged between client and server during sync. The
/// same shape is used for upload (push) and download (pull).
/// </summary>
public sealed record ChangeEnvelope(
    string EntityType,
    Guid EntityId,
    SyncOperation Operation,
    string PayloadJson,
    long Version,
    string DeviceId,
    DateTimeOffset ModifiedAtUtc);

/// <summary>The payload uploaded to the server containing locally-made changes.</summary>
public sealed record PushRequest(string DeviceId, IReadOnlyList<ChangeEnvelope> Changes);

/// <summary>A change the server rejected because a newer version already exists.</summary>
public sealed record SyncConflict(string EntityType, Guid EntityId, long ServerVersion, ChangeEnvelope ServerChange);

/// <summary>The server's response to a push.</summary>
public sealed record PushResponse(
    IReadOnlyList<Guid> AcceptedEntityIds,
    IReadOnlyList<SyncConflict> Conflicts);

/// <summary>A request for all server changes newer than <paramref name="SinceUtc"/>.</summary>
public sealed record PullRequest(string DeviceId, DateTimeOffset? SinceUtc);

/// <summary>The server's response to a pull.</summary>
public sealed record PullResponse(
    IReadOnlyList<ChangeEnvelope> Changes,
    DateTimeOffset ServerTimeUtc);
