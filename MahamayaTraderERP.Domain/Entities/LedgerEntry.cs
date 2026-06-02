using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Domain.Entities;

/// <summary>Whether a financial record concerns a customer or a supplier.</summary>
public enum PartyType
{
    /// <summary>A customer (receivable).</summary>
    Customer,

    /// <summary>A supplier (payable).</summary>
    Supplier
}

/// <summary>The business event a ledger entry represents.</summary>
public enum LedgerEntryType
{
    /// <summary>An opening balance carried into the system.</summary>
    Opening,

    /// <summary>A sale to a customer (increases receivable).</summary>
    Sale,

    /// <summary>A purchase from a supplier (increases payable).</summary>
    Purchase,

    /// <summary>A payment received or made (decreases the balance).</summary>
    Payment,

    /// <summary>A return adjustment (decreases the balance).</summary>
    Return
}

/// <summary>
/// An immutable ledger line for a customer or supplier. <see cref="Amount"/> is a
/// signed delta to the party's outstanding balance: positive increases what is owed
/// (a sale for a customer, a purchase for a supplier), negative decreases it
/// (payments and returns). A party's outstanding balance is its opening balance plus
/// the sum of its ledger amounts.
/// </summary>
public class LedgerEntry : AuditableEntity
{
    /// <summary>Gets or sets whether the entry concerns a customer or supplier.</summary>
    public PartyType PartyType { get; set; }

    /// <summary>Gets or sets the customer or supplier identifier.</summary>
    public Guid PartyId { get; set; }

    /// <summary>Gets or sets the kind of event.</summary>
    public LedgerEntryType EntryType { get; set; }

    /// <summary>Gets or sets the signed change to the outstanding balance.</summary>
    public decimal Amount { get; set; }

    /// <summary>Gets or sets the date of the entry.</summary>
    public DateTimeOffset EntryDate { get; set; }

    /// <summary>Gets or sets a reference to the source document (order/return/payment number).</summary>
    public string? Reference { get; set; }

    /// <summary>Gets or sets optional notes.</summary>
    public string? Notes { get; set; }
}
