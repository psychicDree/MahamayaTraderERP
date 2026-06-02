using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>The lifecycle state of a purchase order.</summary>
public enum PurchaseOrderStatus
{
    /// <summary>Created but not yet approved.</summary>
    Draft,

    /// <summary>Approved and sent to the supplier.</summary>
    Approved,

    /// <summary>Goods have been received against the order.</summary>
    Received,

    /// <summary>Cancelled before completion.</summary>
    Cancelled
}

/// <summary>An order placed with a supplier to purchase stock.</summary>
public class PurchaseOrder : AuditableEntity
{
    /// <summary>Gets or sets the human-readable order number.</summary>
    public required string OrderNumber { get; set; }

    /// <summary>Gets or sets the supplier the order is placed with.</summary>
    public Guid SupplierId { get; set; }

    /// <summary>Gets or sets the navigation to the supplier.</summary>
    public Supplier? Supplier { get; set; }

    /// <summary>Gets or sets the current status.</summary>
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;

    /// <summary>Gets or sets the date the order was placed.</summary>
    public DateTimeOffset OrderDate { get; set; }

    /// <summary>Gets or sets the expected delivery date, if any.</summary>
    public DateTimeOffset? ExpectedDate { get; set; }

    /// <summary>Gets or sets the total value of the order (sum of line totals).</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Gets or sets optional notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets the order lines.</summary>
    public ICollection<PurchaseOrderLine> Lines { get; } = new List<PurchaseOrderLine>();
}

/// <summary>A single product line within a <see cref="PurchaseOrder"/>.</summary>
public class PurchaseOrderLine : AuditableEntity
{
    /// <summary>Gets or sets the owning purchase order.</summary>
    public Guid PurchaseOrderId { get; set; }

    /// <summary>Gets or sets the navigation to the purchase order.</summary>
    public PurchaseOrder? PurchaseOrder { get; set; }

    /// <summary>Gets or sets the product being purchased.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Gets or sets the navigation to the product.</summary>
    public Product? Product { get; set; }

    /// <summary>Gets or sets the quantity ordered.</summary>
    public int Quantity { get; set; }

    /// <summary>Gets or sets the agreed unit price.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Gets or sets the line total (<see cref="Quantity"/> × <see cref="UnitPrice"/>).</summary>
    public decimal LineTotal { get; set; }
}
