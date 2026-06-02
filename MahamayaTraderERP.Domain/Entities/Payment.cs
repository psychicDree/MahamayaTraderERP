using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>How a payment was made.</summary>
public enum PaymentMethod
{
    /// <summary>Cash.</summary>
    Cash,

    /// <summary>Bank transfer / NEFT / RTGS.</summary>
    BankTransfer,

    /// <summary>UPI.</summary>
    Upi,

    /// <summary>Cheque.</summary>
    Cheque,

    /// <summary>Card.</summary>
    Card,

    /// <summary>Any other method.</summary>
    Other
}

/// <summary>
/// A payment received from a customer or made to a supplier. Payments are recorded
/// manually by the operator once confirmed in real life; each one posts a matching
/// ledger entry that reduces the party's outstanding balance.
/// </summary>
public class Payment : AuditableEntity
{
    /// <summary>Gets or sets the human-readable payment number.</summary>
    public required string PaymentNumber { get; set; }

    /// <summary>Gets or sets whether the payment is from a customer or to a supplier.</summary>
    public PartyType PartyType { get; set; }

    /// <summary>Gets or sets the customer or supplier identifier.</summary>
    public Guid PartyId { get; set; }

    /// <summary>Gets or sets the payment amount (always positive).</summary>
    public decimal Amount { get; set; }

    /// <summary>Gets or sets the payment method.</summary>
    public PaymentMethod Method { get; set; }

    /// <summary>Gets or sets the date the payment was made/received.</summary>
    public DateTimeOffset PaymentDate { get; set; }

    /// <summary>Gets or sets an external reference (cheque no., transaction id, etc.).</summary>
    public string? Reference { get; set; }

    /// <summary>Gets or sets optional notes.</summary>
    public string? Notes { get; set; }
}
