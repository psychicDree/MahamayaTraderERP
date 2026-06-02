using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Inventory.Common;
using MahamayaTraderERP.Application.Ledgers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Purchases.Commands;

/// <summary>Approves a draft purchase order.</summary>
public sealed record ApprovePurchaseOrderCommand(Guid Id) : IRequest<Result>;

/// <summary>Receives an approved purchase order, stocking in every line.</summary>
public sealed record ReceivePurchaseOrderCommand(Guid Id) : IRequest<Result>;

/// <summary>Cancels a purchase order that has not yet been received.</summary>
public sealed record CancelPurchaseOrderCommand(Guid Id) : IRequest<Result>;

/// <summary>Handles <see cref="ApprovePurchaseOrderCommand"/>.</summary>
public sealed class ApprovePurchaseOrderCommandHandler : IRequestHandler<ApprovePurchaseOrderCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public ApprovePurchaseOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(ApprovePurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return Result.Failure($"Purchase order '{request.Id}' was not found.");
        }

        if (order.Status != PurchaseOrderStatus.Draft)
        {
            return Result.Failure($"Only draft purchase orders can be approved (current status: {order.Status}).");
        }

        order.Status = PurchaseOrderStatus.Approved;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="ReceivePurchaseOrderCommand"/>.</summary>
public sealed class ReceivePurchaseOrderCommandHandler : IRequestHandler<ReceivePurchaseOrderCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public ReceivePurchaseOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(ReceivePurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.PurchaseOrders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return Result.Failure($"Purchase order '{request.Id}' was not found.");
        }

        if (order.Status != PurchaseOrderStatus.Approved)
        {
            return Result.Failure($"Only approved purchase orders can be received (current status: {order.Status}).");
        }

        var productIds = order.Lines.Select(l => l.ProductId).Distinct().ToList();
        Dictionary<Guid, Product> products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (PurchaseOrderLine line in order.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out Product? product))
            {
                return Result.Failure($"Product '{line.ProductId}' on the order no longer exists.");
            }

            InventoryTransaction movement = StockLedger.Apply(
                product, InventoryTransactionType.StockIn, line.Quantity, order.OrderNumber, line.UnitPrice);
            _context.InventoryTransactions.Add(movement);
        }

        // Posting the purchase to the supplier's ledger (increases payable).
        _context.LedgerEntries.Add(LedgerEntryFactory.Create(
            PartyType.Supplier, order.SupplierId, LedgerEntryType.Purchase,
            order.TotalAmount, order.OrderNumber, DateTimeOffset.UtcNow));

        order.Status = PurchaseOrderStatus.Received;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="CancelPurchaseOrderCommand"/>.</summary>
public sealed class CancelPurchaseOrderCommandHandler : IRequestHandler<CancelPurchaseOrderCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public CancelPurchaseOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(CancelPurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return Result.Failure($"Purchase order '{request.Id}' was not found.");
        }

        if (order.Status == PurchaseOrderStatus.Received)
        {
            return Result.Failure("A received purchase order cannot be cancelled.");
        }

        if (order.Status == PurchaseOrderStatus.Cancelled)
        {
            return Result.Failure("The purchase order is already cancelled.");
        }

        order.Status = PurchaseOrderStatus.Cancelled;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
