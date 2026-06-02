using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Ledgers.Common;

/// <summary>Builds <see cref="LedgerEntry"/> instances with consistent sign conventions.</summary>
public static class LedgerEntryFactory
{
    /// <summary>
    /// Creates a ledger entry. <paramref name="amount"/> is a signed delta to the
    /// party's outstanding balance: positive increases what is owed (sale/purchase),
    /// negative decreases it (payment/return).
    /// </summary>
    public static LedgerEntry Create(
        PartyType partyType,
        Guid partyId,
        LedgerEntryType entryType,
        decimal amount,
        string? reference,
        DateTimeOffset entryDate) => new()
    {
        PartyType = partyType,
        PartyId = partyId,
        EntryType = entryType,
        Amount = amount,
        Reference = reference,
        EntryDate = entryDate
    };
}
