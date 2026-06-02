using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>
/// A grouping that classifies <see cref="Product"/> items (for example
/// "Hardware", "Cement", or "Electricals").
/// </summary>
public class ProductCategory : AuditableEntity
{
    /// <summary>Gets or sets the display name of the category.</summary>
    public required string Name { get; set; }

    /// <summary>Gets or sets an optional description of the category.</summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the category is active and may be
    /// assigned to products. Inactive categories are retained for historical data.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Gets the products that belong to this category.</summary>
    public ICollection<Product> Products { get; } = new List<Product>();
}
