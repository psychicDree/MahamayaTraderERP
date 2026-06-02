using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Inventory.Common;
using MahamayaTraderERP.Application.Ledgers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Returns.Commands;

/// <summary>Approves a pending return and reconciles inventory.</summary>
public sealed record ApproveReturnCommand(Guid Id) : IRequest<Result>;

/// <summary>Rejects a pending return (no stock effect).</summary>
public sealed record RejectReturnCommand(Guid Id) : IRequest<Result>;

/// <summary>
/// Handles <see cref="ApproveReturnCommand"/>. Customer returns restock goods in
/// <see cref="ReturnLineCondition.Good"/> condition (damaged goods are written off and
/// not restocked); supplier returns ship goods out, guarded against overselling.
/// </summary>
public sealed class ApproveReturnCommandHandler : IRequestHandler<ApproveReturnCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public ApproveReturnCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(ApproveReturnCommand request, CancellationToken cancellationToken)
    {
        var ret = await _context.Returns
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
        if (ret is null)
        {
            return Result.Failure($"Return '{request.Id}' was not found.");
        }

        if (ret.Status != ReturnStatus.Pending)
        {
            return Result.Failure($"Only pending returns can be approved (current status: {ret.Status}).");
        }

        var productIds = ret.Lines.Select(l => l.ProductId).Distinct().ToList();
        Dictionary<Guid, Product> products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return ret.Type == ReturnType.Customer
            ? await ApplyCustomerReturnAsync(ret, products, cancellationToken)
            : await ApplySupplierReturnAsync(ret, products, cancellationToken);
    }

    private async Task<Result> ApplyCustomerReturnAsync(
        ReturnOrder ret, Dictionary<Guid, Product> products, CancellationToken cancellationToken)
    {
        foreach (ReturnLine line in ret.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out Product? product))
            {
                return Result.Failure($"Product '{line.ProductId}' on the return no longer exists.");
            }

            // Damaged goods are written off — they do not re-enter sellable stock.
            if (line.Condition == ReturnLineCondition.Good)
            {
                _context.InventoryTransactions.Add(StockLedger.Apply(
                    product, InventoryTransactionType.StockIn, line.Quantity, ret.ReturnNumber, product.CostPrice));
            }
        }

        // Credit the customer's ledger for the full return value (reduces receivable),
        // regardless of restock condition.
        _context.LedgerEntries.Add(LedgerEntryFactory.Create(
            PartyType.Customer, ret.CustomerId!.Value, LedgerEntryType.Return,
            -ret.TotalAmount, ret.ReturnNumber, DateTimeOffset.UtcNow));

        ret.Status = ReturnStatus.Approved;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Result> ApplySupplierReturnAsync(
        ReturnOrder ret, Dictionary<Guid, Product> products, CancellationToken cancellationToken)
    {
        var required = ret.Lines
            .GroupBy(l => l.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        var shortfalls = new List<string>();
        foreach ((Guid productId, int qty) in required)
        {
            if (!products.TryGetValue(productId, out Product? product))
            {
                return Result.Failure($"Product '{productId}' on the return no longer exists.");
            }

            if (product.StockQuantity < qty)
            {
                shortfalls.Add($"{product.Name}: on hand {product.StockQuantity}, returning {qty}");
            }
        }

        if (shortfalls.Count > 0)
        {
            return Result.Failure($"Insufficient stock to return to supplier — {string.Join("; ", shortfalls)}.");
        }

        foreach (ReturnLine line in ret.Lines)
        {
            Product product = products[line.ProductId];
            _context.InventoryTransactions.Add(StockLedger.Apply(
                product, InventoryTransactionType.StockOut, line.Quantity, ret.ReturnNumber, line.UnitPrice));
        }

        // Debit the supplier's ledger for the full return value (reduces payable).
        _context.LedgerEntries.Add(LedgerEntryFactory.Create(
            PartyType.Supplier, ret.SupplierId!.Value, LedgerEntryType.Return,
            -ret.TotalAmount, ret.ReturnNumber, DateTimeOffset.UtcNow));

        ret.Status = ReturnStatus.Approved;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="RejectReturnCommand"/>.</summary>
public sealed class RejectReturnCommandHandler : IRequestHandler<RejectReturnCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public RejectReturnCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(RejectReturnCommand request, CancellationToken cancellationToken)
    {
        var ret = await _context.Returns.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
        if (ret is null)
        {
            return Result.Failure($"Return '{request.Id}' was not found.");
        }

        if (ret.Status != ReturnStatus.Pending)
        {
            return Result.Failure($"Only pending returns can be rejected (current status: {ret.Status}).");
        }

        ret.Status = ReturnStatus.Rejected;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
