using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>The nature of a stock movement.</summary>
public enum InventoryTransactionType
{
    /// <summary>Stock added (e.g. goods received).</summary>
    StockIn,

    /// <summary>Stock removed (e.g. goods sold or written off).</summary>
    StockOut,

    /// <summary>Manual correction of the on-hand quantity.</summary>
    Adjustment
}

/// <summary>
/// An immutable ledger entry recording a change to a product's on-hand quantity.
/// The product's running <see cref="Product.StockQuantity"/> is the sum of these.
/// </summary>
public class InventoryTransaction : AuditableEntity
{
    /// <summary>Gets or sets the product whose stock changed.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Gets or sets the navigation to the product.</summary>
    public Product? Product { get; set; }

    /// <summary>Gets or sets the kind of movement.</summary>
    public InventoryTransactionType Type { get; set; }

    /// <summary>Gets or sets the signed change in quantity (positive for in, negative for out).</summary>
    public int QuantityChange { get; set; }

    /// <summary>Gets or sets the resulting on-hand quantity after this movement.</summary>
    public int ResultingQuantity { get; set; }

    /// <summary>Gets or sets the unit cost associated with the movement, if applicable.</summary>
    public decimal? UnitCost { get; set; }

    /// <summary>Gets or sets a free-form reference (e.g. a document number).</summary>
    public string? Reference { get; set; }

    /// <summary>Gets or sets optional notes describing the reason for the movement.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets or sets the instant the movement occurred.</summary>
    public DateTimeOffset OccurredAt { get; set; }
}
