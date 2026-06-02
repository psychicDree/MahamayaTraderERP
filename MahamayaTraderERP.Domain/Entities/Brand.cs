using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>
/// A manufacturer or brand under which <see cref="Product"/> items are sold
/// (for example "Asian Paints" or "Tata").
/// </summary>
public class Brand : AuditableEntity
{
    /// <summary>Gets or sets the display name of the brand.</summary>
    public required string Name { get; set; }

    /// <summary>Gets or sets an optional description of the brand.</summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the brand is active and may be
    /// assigned to products. Inactive brands are retained for historical data.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Gets the products that belong to this brand.</summary>
    public ICollection<Product> Products { get; } = new List<Product>();
}
