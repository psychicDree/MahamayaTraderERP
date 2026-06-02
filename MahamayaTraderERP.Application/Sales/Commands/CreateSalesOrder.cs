using FluentValidation;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Sales.Commands;

/// <summary>One line of a new sales order.</summary>
public sealed record SalesOrderLineInput(Guid ProductId, int Quantity, decimal UnitPrice);

/// <summary>Creates a draft sales order with its lines and computed total.</summary>
public sealed record CreateSalesOrderCommand(
    Guid CustomerId,
    string? Notes,
    IReadOnlyList<SalesOrderLineInput> Lines) : IRequest<Result<Guid>>;

/// <summary>Validates <see cref="CreateSalesOrderCommand"/>.</summary>
public sealed class CreateSalesOrderCommandValidator : AbstractValidator<CreateSalesOrderCommand>
{
    public CreateSalesOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty().WithMessage("A sales order must have at least one line.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
        });
    }
}

/// <summary>Handles <see cref="CreateSalesOrderCommand"/>.</summary>
public sealed class CreateSalesOrderCommandHandler : IRequestHandler<CreateSalesOrderCommand, Result<Guid>>
{
    private readonly IApplicationDbContext _context;

    public CreateSalesOrderCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<Guid>> Handle(CreateSalesOrderCommand request, CancellationToken cancellationToken)
    {
        if (!await _context.Customers.AnyAsync(c => c.Id == request.CustomerId, cancellationToken))
        {
            return Result<Guid>.Failure($"Customer '{request.CustomerId}' was not found.");
        }

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        int existingProducts = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .CountAsync(cancellationToken);
        if (existingProducts != productIds.Count)
        {
            return Result<Guid>.Failure("One or more products on the order were not found.");
        }

        var order = new SalesOrder
        {
            OrderNumber = $"SO-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            CustomerId = request.CustomerId,
            Status = SalesOrderStatus.Draft,
            OrderDate = DateTimeOffset.UtcNow,
            Notes = request.Notes
        };

        foreach (SalesOrderLineInput input in request.Lines)
        {
            order.Lines.Add(new SalesOrderLine
            {
                ProductId = input.ProductId,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                LineTotal = input.Quantity * input.UnitPrice
            });
        }

        order.TotalAmount = order.Lines.Sum(l => l.LineTotal);

        _context.SalesOrders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(order.Id);
    }
}
