using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Suppliers.Commands;

/// <summary>Deletes a supplier (soft delete).</summary>
public sealed record DeleteSupplierCommand(Guid Id) : IRequest<Result>;

/// <summary>Handles <see cref="DeleteSupplierCommand"/>.</summary>
public sealed class DeleteSupplierCommandHandler : IRequestHandler<DeleteSupplierCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public DeleteSupplierCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(DeleteSupplierCommand request, CancellationToken cancellationToken)
    {
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken);
        if (supplier is null)
        {
            return Result.Failure($"Supplier '{request.Id}' was not found.");
        }

        _context.Suppliers.Remove(supplier);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
