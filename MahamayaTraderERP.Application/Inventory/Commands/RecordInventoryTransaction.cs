using FluentValidation;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Inventory.Commands;

/// <summary>
/// Records a stock movement and updates the product's on-hand quantity. For
/// <see cref="InventoryTransactionType.StockIn"/>/<see cref="InventoryTransactionType.StockOut"/>
/// the quantity is a positive magnitude; for <see cref="InventoryTransactionType.Adjustment"/>
/// it is a signed delta.
/// </summary>
public sealed record RecordInventoryTransactionCommand(
    Guid ProductId,
    InventoryTransactionType Type,
    int Quantity,
    decimal? UnitCost = null,
    string? Reference = null,
    string? Notes = null) : IRequest<Result<Guid>>;

/// <summary>Validates <see cref="RecordInventoryTransactionCommand"/>.</summary>
public sealed class RecordInventoryTransactionCommandValidator
    : AbstractValidator<RecordInventoryTransactionCommand>
{
    public RecordInventoryTransactionCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).NotEqual(0);
        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .When(x => x.Type != InventoryTransactionType.Adjustment)
            .WithMessage("Quantity must be positive for stock-in and stock-out movements.");
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0).When(x => x.UnitCost.HasValue);
        RuleFor(x => x.Reference).MaximumLength(100);
    }
}

/// <summary>Handles <see cref="RecordInventoryTransactionCommand"/>.</summary>
public sealed class RecordInventoryTransactionCommandHandler
    : IRequestHandler<RecordInventoryTransactionCommand, Result<Guid>>
{
    private readonly IApplicationDbContext _context;

    public RecordInventoryTransactionCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<Guid>> Handle(
        RecordInventoryTransactionCommand request, CancellationToken cancellationToken)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken);
        if (product is null)
        {
            return Result<Guid>.Failure($"Product '{request.ProductId}' was not found.");
        }

        int change = request.Type switch
        {
            InventoryTransactionType.StockIn => request.Quantity,
            InventoryTransactionType.StockOut => -request.Quantity,
            _ => request.Quantity
        };

        int resulting = product.StockQuantity + change;
        if (resulting < 0)
        {
            return Result<Guid>.Failure(
                $"Insufficient stock: on hand {product.StockQuantity}, requested change {change}.");
        }

        product.StockQuantity = resulting;

        var transaction = new InventoryTransaction
        {
            ProductId = product.Id,
            Type = request.Type,
            QuantityChange = change,
            ResultingQuantity = resulting,
            UnitCost = request.UnitCost,
            Reference = request.Reference,
            Notes = request.Notes,
            OccurredAt = DateTimeOffset.UtcNow
        };

        _context.InventoryTransactions.Add(transaction);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(transaction.Id);
    }
}
