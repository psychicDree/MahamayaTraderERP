using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Application.Synchronization;

/// <summary>Builds <see cref="ChangeEnvelope"/> instances from server entities.</summary>
public static class SyncEnvelopeFactory
{
    /// <summary>Creates a change envelope describing the current state of an entity.</summary>
    public static ChangeEnvelope Create(AuditableEntity entity) => new(
        entity.GetType().Name,
        entity.Id,
        entity.IsDeleted ? SyncOperation.Delete : SyncOperation.Update,
        SyncJson.Serialize(entity),
        entity.Version,
        entity.DeviceId ?? string.Empty,
        entity.UpdatedAt ?? entity.CreatedAt);
}
