using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Customers.Commands;

/// <summary>Deletes a customer (soft delete).</summary>
public sealed record DeleteCustomerCommand(Guid Id) : IRequest<Result>;

/// <summary>Handles <see cref="DeleteCustomerCommand"/>.</summary>
public sealed class DeleteCustomerCommandHandler : IRequestHandler<DeleteCustomerCommand, Result>
{
    private readonly IApplicationDbContext _context;

    public DeleteCustomerCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result> Handle(DeleteCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (customer is null)
        {
            return Result.Failure($"Customer '{request.Id}' was not found.");
        }

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
