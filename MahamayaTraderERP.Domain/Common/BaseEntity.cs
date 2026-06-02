namespace MahamayaTraderERP.Domain.Common;

/// <summary>
/// Base type for all persistent domain entities. Provides the identity key common
/// to every entity.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>Gets or sets the unique identifier for this entity.</summary>
    public Guid Id { get; set; }
}
