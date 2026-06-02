using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Inventory.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Inventory.Queries;

/// <summary>Returns the stock movement history, optionally filtered to one product.</summary>
public sealed record GetInventoryTransactionsQuery(
    Guid? ProductId = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<InventoryTransactionDto>>>;

/// <summary>Handles <see cref="GetInventoryTransactionsQuery"/>.</summary>
public sealed class GetInventoryTransactionsQueryHandler
    : IRequestHandler<GetInventoryTransactionsQuery, Result<PagedResult<InventoryTransactionDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public GetInventoryTransactionsQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<InventoryTransactionDto>>> Handle(
        GetInventoryTransactionsQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<InventoryTransaction> query = _context.InventoryTransactions.AsNoTracking();

        if (request.ProductId is { } productId)
        {
            query = query.Where(t => t.ProductId == productId);
        }

        int total = await query.CountAsync(cancellationToken);
        List<InventoryTransactionDto> items = await query
            .OrderByDescending(t => t.OccurredAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(InventoryTransactionDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<InventoryTransactionDto>>.Success(
            new PagedResult<InventoryTransactionDto>(items, pageNumber, pageSize, total));
    }
}
