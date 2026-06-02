using FluentValidation;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Returns.Commands;

/// <summary>One line of a new return.</summary>
public sealed record ReturnLineInput(Guid ProductId, int Quantity, decimal UnitPrice, ReturnLineCondition Condition);

/// <summary>Raises a pending return (customer or supplier). Stock is reconciled on approval.</summary>
public sealed record CreateReturnCommand(
    ReturnType Type,
    Guid? CustomerId,
    Guid? SupplierId,
    Guid? SalesOrderId,
    Guid? PurchaseOrderId,
    string? Reason,
    IReadOnlyList<ReturnLineInput> Lines) : IRequest<Result<Guid>>;

/// <summary>Validates <see cref="CreateReturnCommand"/>.</summary>
public sealed class CreateReturnCommandValidator : AbstractValidator<CreateReturnCommand>
{
    public CreateReturnCommandValidator()
    {
        RuleFor(x => x.Lines).NotEmpty().WithMessage("A return must have at least one line.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
        });

        When(x => x.Type == ReturnType.Customer, () =>
        {
            RuleFor(x => x.CustomerId)
                .Must(id => id is { } value && value != Guid.Empty)
                .WithMessage("A customer return requires a customer.");
        });

        When(x => x.Type == ReturnType.Supplier, () =>
        {
            RuleFor(x => x.SupplierId)
                .Must(id => id is { } value && value != Guid.Empty)
                .WithMessage("A supplier return requires a supplier.");
        });
    }
}

/// <summary>Handles <see cref="CreateReturnCommand"/>.</summary>
public sealed class CreateReturnCommandHandler : IRequestHandler<CreateReturnCommand, Result<Guid>>
{
    private readonly IApplicationDbContext _context;

    public CreateReturnCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<Guid>> Handle(CreateReturnCommand request, CancellationToken cancellationToken)
    {
        if (request.Type == ReturnType.Customer)
        {
            if (!await _context.Customers.AnyAsync(c => c.Id == request.CustomerId, cancellationToken))
            {
                return Result<Guid>.Failure($"Customer '{request.CustomerId}' was not found.");
            }
        }
        else if (!await _context.Suppliers.AnyAsync(s => s.Id == request.SupplierId, cancellationToken))
        {
            return Result<Guid>.Failure($"Supplier '{request.SupplierId}' was not found.");
        }

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        int existing = await _context.Products.Where(p => productIds.Contains(p.Id)).CountAsync(cancellationToken);
        if (existing != productIds.Count)
        {
            return Result<Guid>.Failure("One or more products on the return were not found.");
        }

        string prefix = request.Type == ReturnType.Customer ? "CRN" : "SRN";
        var ret = new ReturnOrder
        {
            ReturnNumber = $"{prefix}-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            Type = request.Type,
            Status = ReturnStatus.Pending,
            CustomerId = request.Type == ReturnType.Customer ? request.CustomerId : null,
            SupplierId = request.Type == ReturnType.Supplier ? request.SupplierId : null,
            SalesOrderId = request.SalesOrderId,
            PurchaseOrderId = request.PurchaseOrderId,
            ReturnDate = DateTimeOffset.UtcNow,
            Reason = request.Reason
        };

        foreach (ReturnLineInput input in request.Lines)
        {
            ret.Lines.Add(new ReturnLine
            {
                ProductId = input.ProductId,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                LineTotal = input.Quantity * input.UnitPrice,
                Condition = input.Condition
            });
        }

        ret.TotalAmount = ret.Lines.Sum(l => l.LineTotal);

        _context.Returns.Add(ret);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(ret.Id);
    }
}
