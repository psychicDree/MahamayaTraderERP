using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>A buyer the business sells goods to.</summary>
public class Customer : AuditableEntity
{
    /// <summary>Gets or sets the customer's name.</summary>
    public required string Name { get; set; }

    /// <summary>Gets or sets the primary contact person.</summary>
    public string? ContactPerson { get; set; }

    /// <summary>Gets or sets the contact email address.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the contact phone number.</summary>
    public string? Phone { get; set; }

    /// <summary>Gets or sets the postal address.</summary>
    public string? Address { get; set; }

    /// <summary>Gets or sets the maximum outstanding credit allowed for this customer.</summary>
    public decimal CreditLimit { get; set; }

    /// <summary>
    /// Gets or sets the opening receivable balance carried over when the customer was
    /// added. Positive means the customer owes the business.
    /// </summary>
    public decimal OpeningBalance { get; set; }

    /// <summary>Gets or sets a value indicating whether the customer is active.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Gets the sales orders placed by this customer.</summary>
    public ICollection<SalesOrder> SalesOrders { get; } = new List<SalesOrder>();
}
