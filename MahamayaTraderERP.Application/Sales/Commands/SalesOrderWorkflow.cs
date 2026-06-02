using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Inventory.Common;
using MahamayaTraderERP.Application.Ledgers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Sales.Commands;

/// <summary>Confirms a draft sales order.</summary>
public sealed record ConfirmSalesOrderCommand(Guid Id) : IRequest<Result>;

/// <summary>Fulfills a confirmed sales order, stocking out every line.</summary>
public sealed record FulfillSalesOrderCommand(Guid Id) : IRequest<Result>;

/// <summary>Cancels a sales order that has not yet been fulfilled.</summary>
public sealed record CancelSalesOrderCommand(Guid Id) : IRequest<Result>;

/// <summary>Handles <see cref="ConfirmSalesOrderCommand"/>.</summary>
public sealed class ConfirmSalesOrderCommandHandler : IRequestHandler<ConfirmSalesOrderCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public ConfirmSalesOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(ConfirmSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.SalesOrders.FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return Result.Failure($"Sales order '{request.Id}' was not found.");
        }

        if (order.Status != SalesOrderStatus.Draft)
        {
            return Result.Failure($"Only draft sales orders can be confirmed (current status: {order.Status}).");
        }

        order.Status = SalesOrderStatus.Confirmed;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="FulfillSalesOrderCommand"/>.</summary>
public sealed class FulfillSalesOrderCommandHandler : IRequestHandler<FulfillSalesOrderCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public FulfillSalesOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(FulfillSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.SalesOrders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return Result.Failure($"Sales order '{request.Id}' was not found.");
        }

        if (order.Status != SalesOrderStatus.Confirmed)
        {
            return Result.Failure($"Only confirmed sales orders can be fulfilled (current status: {order.Status}).");
        }

        var productIds = order.Lines.Select(l => l.ProductId).Distinct().ToList();
        Dictionary<Guid, Product> products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        // Validate sufficiency across all lines (a product may appear more than once).
        var required = order.Lines
            .GroupBy(l => l.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        var shortfalls = new List<string>();
        foreach ((Guid productId, int qty) in required)
        {
            if (!products.TryGetValue(productId, out Product? product))
            {
                return Result.Failure($"Product '{productId}' on the order no longer exists.");
            }

            if (product.StockQuantity < qty)
            {
                shortfalls.Add($"{product.Name}: on hand {product.StockQuantity}, required {qty}");
            }
        }

        if (shortfalls.Count > 0)
        {
            return Result.Failure($"Insufficient stock to fulfill the order — {string.Join("; ", shortfalls)}.");
        }

        foreach (SalesOrderLine line in order.Lines)
        {
            Product product = products[line.ProductId];
            InventoryTransaction movement = StockLedger.Apply(
                product, InventoryTransactionType.StockOut, line.Quantity, order.OrderNumber, product.CostPrice);
            _context.InventoryTransactions.Add(movement);
        }

        // Posting the sale to the customer's ledger (increases receivable).
        _context.LedgerEntries.Add(LedgerEntryFactory.Create(
            PartyType.Customer, order.CustomerId, LedgerEntryType.Sale,
            order.TotalAmount, order.OrderNumber, DateTimeOffset.UtcNow));

        order.Status = SalesOrderStatus.Fulfilled;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

/// <summary>Handles <see cref="CancelSalesOrderCommand"/>.</summary>
public sealed class CancelSalesOrderCommandHandler : IRequestHandler<CancelSalesOrderCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public CancelSalesOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(CancelSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.SalesOrders.FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return Result.Failure($"Sales order '{request.Id}' was not found.");
        }

        if (order.Status == SalesOrderStatus.Fulfilled)
        {
            return Result.Failure("A fulfilled sales order cannot be cancelled.");
        }

        if (order.Status == SalesOrderStatus.Cancelled)
        {
            return Result.Failure("The sales order is already cancelled.");
        }

        order.Status = SalesOrderStatus.Cancelled;
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
