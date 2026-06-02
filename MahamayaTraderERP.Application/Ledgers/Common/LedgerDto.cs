using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Ledgers.Common;

/// <summary>One line of a party ledger, with the running balance after the entry.</summary>
public sealed record LedgerLineDto(
    DateTimeOffset Date,
    LedgerEntryType Type,
    string? Reference,
    decimal Amount,
    decimal Balance);

/// <summary>A party's full ledger with opening and outstanding balances.</summary>
public sealed record LedgerDto(
    Guid PartyId,
    string PartyName,
    PartyType PartyType,
    decimal OpeningBalance,
    decimal OutstandingBalance,
    IReadOnlyList<LedgerLineDto> Lines);

/// <summary>A party with a non-zero outstanding balance (for receivables/payables lists).</summary>
public sealed record OutstandingPartyDto(Guid PartyId, string Name, decimal Outstanding);
