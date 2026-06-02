using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Ledgers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Ledgers.Queries;

/// <summary>Returns a customer's ledger with a running and outstanding balance.</summary>
public sealed record GetCustomerLedgerQuery(Guid CustomerId) : IRequest<Result<LedgerDto>>;

/// <summary>Returns a supplier's ledger with a running and outstanding balance.</summary>
public sealed record GetSupplierLedgerQuery(Guid SupplierId) : IRequest<Result<LedgerDto>>;

/// <summary>Lists customers with a non-zero outstanding receivable.</summary>
public sealed record GetReceivablesQuery : IRequest<Result<IReadOnlyList<OutstandingPartyDto>>>;

/// <summary>Lists suppliers with a non-zero outstanding payable.</summary>
public sealed record GetPayablesQuery : IRequest<Result<IReadOnlyList<OutstandingPartyDto>>>;

/// <summary>Handles <see cref="GetCustomerLedgerQuery"/>.</summary>
public sealed class GetCustomerLedgerQueryHandler : IRequestHandler<GetCustomerLedgerQuery, Result<LedgerDto>>
{
    private readonly IApplicationDbContext _context;

    public GetCustomerLedgerQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<LedgerDto>> Handle(GetCustomerLedgerQuery request, CancellationToken cancellationToken)
    {
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        return customer is null
            ? Result<LedgerDto>.Failure($"Customer '{request.CustomerId}' was not found.")
            : Result<LedgerDto>.Success(await LedgerBuilder.BuildAsync(
                _context, PartyType.Customer, customer.Id, customer.Name, customer.OpeningBalance, cancellationToken));
    }
}

/// <summary>Handles <see cref="GetSupplierLedgerQuery"/>.</summary>
public sealed class GetSupplierLedgerQueryHandler : IRequestHandler<GetSupplierLedgerQuery, Result<LedgerDto>>
{
    private readonly IApplicationDbContext _context;

    public GetSupplierLedgerQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<LedgerDto>> Handle(GetSupplierLedgerQuery request, CancellationToken cancellationToken)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken);

        return supplier is null
            ? Result<LedgerDto>.Failure($"Supplier '{request.SupplierId}' was not found.")
            : Result<LedgerDto>.Success(await LedgerBuilder.BuildAsync(
                _context, PartyType.Supplier, supplier.Id, supplier.Name, supplier.OpeningBalance, cancellationToken));
    }
}

/// <summary>Handles <see cref="GetReceivablesQuery"/>.</summary>
public sealed class GetReceivablesQueryHandler
    : IRequestHandler<GetReceivablesQuery, Result<IReadOnlyList<OutstandingPartyDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetReceivablesQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<IReadOnlyList<OutstandingPartyDto>>> Handle(
        GetReceivablesQuery request, CancellationToken cancellationToken)
    {
        var parties = await _context.Customers
            .AsNoTracking()
            .Select(c => new { c.Id, c.Name, c.OpeningBalance })
            .ToListAsync(cancellationToken);

        var sums = await LedgerBuilder.SumByPartyAsync(_context, PartyType.Customer, cancellationToken);

        IReadOnlyList<OutstandingPartyDto> result = parties
            .Select(p => new OutstandingPartyDto(p.Id, p.Name,
                p.OpeningBalance + (sums.TryGetValue(p.Id, out decimal s) ? s : 0m)))
            .Where(p => p.Outstanding != 0m)
            .OrderByDescending(p => p.Outstanding)
            .ToList();

        return Result<IReadOnlyList<OutstandingPartyDto>>.Success(result);
    }
}

/// <summary>Handles <see cref="GetPayablesQuery"/>.</summary>
public sealed class GetPayablesQueryHandler
    : IRequestHandler<GetPayablesQuery, Result<IReadOnlyList<OutstandingPartyDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetPayablesQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<IReadOnlyList<OutstandingPartyDto>>> Handle(
        GetPayablesQuery request, CancellationToken cancellationToken)
    {
        var parties = await _context.Suppliers
            .AsNoTracking()
            .Select(s => new { s.Id, s.Name, s.OpeningBalance })
            .ToListAsync(cancellationToken);

        var sums = await LedgerBuilder.SumByPartyAsync(_context, PartyType.Supplier, cancellationToken);

        IReadOnlyList<OutstandingPartyDto> result = parties
            .Select(p => new OutstandingPartyDto(p.Id, p.Name,
                p.OpeningBalance + (sums.TryGetValue(p.Id, out decimal s) ? s : 0m)))
            .Where(p => p.Outstanding != 0m)
            .OrderByDescending(p => p.Outstanding)
            .ToList();

        return Result<IReadOnlyList<OutstandingPartyDto>>.Success(result);
    }
}

/// <summary>Shared logic for assembling ledgers and outstanding balances.</summary>
internal static class LedgerBuilder
{
    public static async Task<LedgerDto> BuildAsync(
        IApplicationDbContext context,
        PartyType partyType,
        Guid partyId,
        string partyName,
        decimal openingBalance,
        CancellationToken cancellationToken)
    {
        List<LedgerEntry> entries = await context.LedgerEntries
            .AsNoTracking()
            .Where(e => e.PartyType == partyType && e.PartyId == partyId)
            .OrderBy(e => e.EntryDate)
            .ToListAsync(cancellationToken);

        decimal running = openingBalance;
        var lines = new List<LedgerLineDto>(entries.Count);
        foreach (LedgerEntry entry in entries)
        {
            running += entry.Amount;
            lines.Add(new LedgerLineDto(entry.EntryDate, entry.EntryType, entry.Reference, entry.Amount, running));
        }

        return new LedgerDto(partyId, partyName, partyType, openingBalance, running, lines);
    }

    public static async Task<Dictionary<Guid, decimal>> SumByPartyAsync(
        IApplicationDbContext context,
        PartyType partyType,
        CancellationToken cancellationToken)
    {
        var grouped = await context.LedgerEntries
            .AsNoTracking()
            .Where(e => e.PartyType == partyType)
            .GroupBy(e => e.PartyId)
            .Select(g => new { PartyId = g.Key, Sum = g.Sum(e => e.Amount) })
            .ToListAsync(cancellationToken);

        return grouped.ToDictionary(x => x.PartyId, x => x.Sum);
    }
}
