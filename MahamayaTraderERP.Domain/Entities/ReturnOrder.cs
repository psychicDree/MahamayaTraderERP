using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>Which side a return involves.</summary>
public enum ReturnType
{
    /// <summary>Goods returned by a customer to the business.</summary>
    Customer,

    /// <summary>Goods returned by the business to a supplier.</summary>
    Supplier
}

/// <summary>The approval state of a return.</summary>
public enum ReturnStatus
{
    /// <summary>Awaiting approval; no stock effect yet.</summary>
    Pending,

    /// <summary>Approved; inventory has been reconciled.</summary>
    Approved,

    /// <summary>Rejected; no stock effect.</summary>
    Rejected
}

/// <summary>The condition of returned goods, which governs whether they re-enter sellable stock.</summary>
public enum ReturnLineCondition
{
    /// <summary>Resellable; re-enters inventory on a customer return.</summary>
    Good,

    /// <summary>Damaged; written off and not added back to sellable stock.</summary>
    Damaged
}

/// <summary>
/// A return document. Customer returns bring goods back into stock (unless damaged);
/// supplier returns send goods out of stock. Stock is reconciled on approval.
/// </summary>
public class ReturnOrder : AuditableEntity
{
    /// <summary>Gets or sets the human-readable return number.</summary>
    public required string ReturnNumber { get; set; }

    /// <summary>Gets or sets which side the return involves.</summary>
    public ReturnType Type { get; set; }

    /// <summary>Gets or sets the current approval status.</summary>
    public ReturnStatus Status { get; set; } = ReturnStatus.Pending;

    /// <summary>Gets or sets the customer (set for <see cref="ReturnType.Customer"/> returns).</summary>
    public Guid? CustomerId { get; set; }

    /// <summary>Gets or sets the navigation to the customer.</summary>
    public Customer? Customer { get; set; }

    /// <summary>Gets or sets the supplier (set for <see cref="ReturnType.Supplier"/> returns).</summary>
    public Guid? SupplierId { get; set; }

    /// <summary>Gets or sets the navigation to the supplier.</summary>
    public Supplier? Supplier { get; set; }

    /// <summary>Gets or sets the originating sales order, if the return references one.</summary>
    public Guid? SalesOrderId { get; set; }

    /// <summary>Gets or sets the originating purchase order, if the return references one.</summary>
    public Guid? PurchaseOrderId { get; set; }

    /// <summary>Gets or sets the date the return was raised.</summary>
    public DateTimeOffset ReturnDate { get; set; }

    /// <summary>Gets or sets the total value of the returned goods.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Gets or sets the reason for the return.</summary>
    public string? Reason { get; set; }

    /// <summary>Gets the return lines.</summary>
    public ICollection<ReturnLine> Lines { get; } = new List<ReturnLine>();
}

/// <summary>A single product line within a <see cref="ReturnOrder"/>.</summary>
public class ReturnLine : AuditableEntity
{
    /// <summary>Gets or sets the owning return.</summary>
    public Guid ReturnOrderId { get; set; }

    /// <summary>Gets or sets the navigation to the return.</summary>
    public ReturnOrder? ReturnOrder { get; set; }

    /// <summary>Gets or sets the product being returned.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Gets or sets the navigation to the product.</summary>
    public Product? Product { get; set; }

    /// <summary>Gets or sets the quantity returned.</summary>
    public int Quantity { get; set; }

    /// <summary>Gets or sets the unit price of the returned item.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Gets or sets the line total (<see cref="Quantity"/> × <see cref="UnitPrice"/>).</summary>
    public decimal LineTotal { get; set; }

    /// <summary>Gets or sets the condition of the returned goods.</summary>
    public ReturnLineCondition Condition { get; set; } = ReturnLineCondition.Good;
}
