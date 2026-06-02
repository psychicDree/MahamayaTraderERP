using FluentValidation;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Purchases.Commands;

/// <summary>One line of a new purchase order.</summary>
public sealed record PurchaseOrderLineInput(Guid ProductId, int Quantity, decimal UnitPrice);

/// <summary>Creates a draft purchase order with its lines and computed total.</summary>
public sealed record CreatePurchaseOrderCommand(
    Guid SupplierId,
    DateTimeOffset? ExpectedDate,
    string? Notes,
    IReadOnlyList<PurchaseOrderLineInput> Lines) : IRequest<Result<Guid>>;

/// <summary>Validates <see cref="CreatePurchaseOrderCommand"/>.</summary>
public sealed class CreatePurchaseOrderCommandValidator : AbstractValidator<CreatePurchaseOrderCommand>
{
    public CreatePurchaseOrderCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty().WithMessage("A purchase order must have at least one line.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
        });
    }
}

/// <summary>Handles <see cref="CreatePurchaseOrderCommand"/>.</summary>
public sealed class CreatePurchaseOrderCommandHandler
    : IRequestHandler<CreatePurchaseOrderCommand, Result<Guid>>
{
    private readonly IApplicationDbContext _context;

    public CreatePurchaseOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<Guid>> Handle(CreatePurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        if (!await _context.Suppliers.AnyAsync(s => s.Id == request.SupplierId, cancellationToken))
        {
            return Result<Guid>.Failure($"Supplier '{request.SupplierId}' was not found.");
        }

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        int existingProducts = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .CountAsync(cancellationToken);
        if (existingProducts != productIds.Count)
        {
            return Result<Guid>.Failure("One or more products on the order were not found.");
        }

        var order = new PurchaseOrder
        {
            OrderNumber = $"PO-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SupplierId = request.SupplierId,
            Status = PurchaseOrderStatus.Draft,
            OrderDate = DateTimeOffset.UtcNow,
            ExpectedDate = request.ExpectedDate,
            Notes = request.Notes
        };

        foreach (PurchaseOrderLineInput input in request.Lines)
        {
            order.Lines.Add(new PurchaseOrderLine
            {
                ProductId = input.ProductId,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                LineTotal = input.Quantity * input.UnitPrice
            });
        }

        order.TotalAmount = order.Lines.Sum(l => l.LineTotal);

        _context.PurchaseOrders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(order.Id);
    }
}
