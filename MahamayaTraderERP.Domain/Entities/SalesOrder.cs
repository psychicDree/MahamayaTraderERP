using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>The lifecycle state of a sales order.</summary>
public enum SalesOrderStatus
{
    /// <summary>Created but not yet confirmed.</summary>
    Draft,

    /// <summary>Confirmed with the customer.</summary>
    Confirmed,

    /// <summary>Goods have been delivered/fulfilled.</summary>
    Fulfilled,

    /// <summary>Cancelled before completion.</summary>
    Cancelled
}

/// <summary>An order placed by a customer to buy goods.</summary>
public class SalesOrder : AuditableEntity
{
    /// <summary>Gets or sets the human-readable order number.</summary>
    public required string OrderNumber { get; set; }

    /// <summary>Gets or sets the customer placing the order.</summary>
    public Guid CustomerId { get; set; }

    /// <summary>Gets or sets the navigation to the customer.</summary>
    public Customer? Customer { get; set; }

    /// <summary>Gets or sets the current status.</summary>
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    /// <summary>Gets or sets the date the order was placed.</summary>
    public DateTimeOffset OrderDate { get; set; }

    /// <summary>Gets or sets the total value of the order (sum of line totals).</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Gets or sets optional notes.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets the order lines.</summary>
    public ICollection<SalesOrderLine> Lines { get; } = new List<SalesOrderLine>();
}

/// <summary>A single product line within a <see cref="SalesOrder"/>.</summary>
public class SalesOrderLine : AuditableEntity
{
    /// <summary>Gets or sets the owning sales order.</summary>
    public Guid SalesOrderId { get; set; }

    /// <summary>Gets or sets the navigation to the sales order.</summary>
    public SalesOrder? SalesOrder { get; set; }

    /// <summary>Gets or sets the product being sold.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Gets or sets the navigation to the product.</summary>
    public Product? Product { get; set; }

    /// <summary>Gets or sets the quantity ordered.</summary>
    public int Quantity { get; set; }

    /// <summary>Gets or sets the unit price charged.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Gets or sets the line total (<see cref="Quantity"/> × <see cref="UnitPrice"/>).</summary>
    public decimal LineTotal { get; set; }
}
