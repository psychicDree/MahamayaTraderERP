namespace MahamayaTraderERP.Domain.Common;

/// <summary>
/// Base type for entities that carry creation/modification audit metadata and
/// support soft deletion. The audit fields are maintained automatically by the
/// persistence layer.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    /// <summary>Gets or sets the UTC instant at which the entity was created.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Gets or sets the identifier of the user who created the entity.</summary>
    public string? CreatedBy { get; set; }

    /// <summary>Gets or sets the UTC instant at which the entity was last modified.</summary>
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>Gets or sets the identifier of the user who last modified the entity.</summary>
    public string? UpdatedBy { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the entity has been soft-deleted.
    /// Soft-deleted rows are retained but excluded from queries by default.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the device on which the entity was last
    /// modified. Used by the offline synchronization engine to attribute changes.
    /// </summary>
    public string? DeviceId { get; set; }

    /// <summary>
    /// Gets or sets a monotonically increasing row version used both as an
    /// optimistic-concurrency token and as the change marker for synchronization.
    /// It is incremented automatically on every modification.
    /// </summary>
    public long Version { get; set; }
}
