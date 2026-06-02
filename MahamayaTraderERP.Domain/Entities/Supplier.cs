using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>A vendor the business purchases stock from.</summary>
public class Supplier : AuditableEntity
{
    /// <summary>Gets or sets the supplier's business name.</summary>
    public required string Name { get; set; }

    /// <summary>Gets or sets the primary contact person.</summary>
    public string? ContactPerson { get; set; }

    /// <summary>Gets or sets the contact email address.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the contact phone number.</summary>
    public string? Phone { get; set; }

    /// <summary>Gets or sets the postal address.</summary>
    public string? Address { get; set; }

    /// <summary>Gets or sets the tax registration number (e.g. GSTIN).</summary>
    public string? TaxNumber { get; set; }

    /// <summary>
    /// Gets or sets the opening payable balance carried over when the supplier was
    /// added to the system. Positive means the business owes the supplier.
    /// </summary>
    public decimal OpeningBalance { get; set; }

    /// <summary>Gets or sets a value indicating whether the supplier is active.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Gets the purchase orders placed with this supplier.</summary>
    public ICollection<PurchaseOrder> PurchaseOrders { get; } = new List<PurchaseOrder>();
}
