using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>
/// A sellable or stockable item handled by the business, including its pricing,
/// inventory levels, and the category it belongs to.
/// </summary>
public class Product : AuditableEntity
{
    /// <summary>Gets or sets the display name of the product.</summary>
    public required string Name { get; set; }

    /// <summary>Gets or sets the stock-keeping unit, a unique business code for the product.</summary>
    public required string Sku { get; set; }

    /// <summary>Gets or sets an optional description of the product.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the unit of measure the product is tracked in (for example "pcs", "kg", "box").</summary>
    public required string UnitOfMeasure { get; set; }

    /// <summary>Gets or sets the price at which the product is sold to customers.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Gets or sets the price at which the product is purchased from suppliers.</summary>
    public decimal CostPrice { get; set; }

    /// <summary>Gets or sets the quantity currently in stock.</summary>
    public int StockQuantity { get; set; }

    /// <summary>Gets or sets the stock level at or below which the product should be reordered.</summary>
    public int ReorderLevel { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the product is active and available
    /// for transactions. Inactive products are retained for historical data.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Gets or sets the identifier of the category this product belongs to.</summary>
    public Guid ProductCategoryId { get; set; }

    /// <summary>Gets or sets the category this product belongs to.</summary>
    public ProductCategory? ProductCategory { get; set; }

    /// <summary>Gets or sets the identifier of the brand this product belongs to, if any.</summary>
    public Guid? BrandId { get; set; }

    /// <summary>Gets or sets the brand this product belongs to, if any.</summary>
    public Brand? Brand { get; set; }
}
