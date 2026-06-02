using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Purchases.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Purchases.Queries;

/// <summary>Retrieves a single purchase order (with lines) by id.</summary>
public sealed record GetPurchaseOrderByIdQuery(Guid Id) : IRequest<Result<PurchaseOrderDto>>;

/// <summary>Lists purchase orders, optionally filtered by supplier or status, paginated.</summary>
public sealed record GetPurchaseOrdersQuery(
    Guid? SupplierId = null,
    PurchaseOrderStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<PurchaseOrderDto>>>;

/// <summary>Handles <see cref="GetPurchaseOrderByIdQuery"/>.</summary>
public sealed class GetPurchaseOrderByIdQueryHandler
    : IRequestHandler<GetPurchaseOrderByIdQuery, Result<PurchaseOrderDto>>
{
    private readonly IApplicationDbContext _context;

    public GetPurchaseOrderByIdQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PurchaseOrderDto>> Handle(
        GetPurchaseOrderByIdQuery request, CancellationToken cancellationToken)
    {
        PurchaseOrderDto? order = await _context.PurchaseOrders
            .AsNoTracking()
            .Where(o => o.Id == request.Id)
            .Select(PurchaseOrderDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return order is null
            ? Result<PurchaseOrderDto>.Failure($"Purchase order '{request.Id}' was not found.")
            : Result<PurchaseOrderDto>.Success(order);
    }
}

/// <summary>Handles <see cref="GetPurchaseOrdersQuery"/>.</summary>
public sealed class GetPurchaseOrdersQueryHandler
    : IRequestHandler<GetPurchaseOrdersQuery, Result<PagedResult<PurchaseOrderDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public GetPurchaseOrdersQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<PurchaseOrderDto>>> Handle(
        GetPurchaseOrdersQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<PurchaseOrder> query = _context.PurchaseOrders.AsNoTracking();

        if (request.SupplierId is { } supplierId)
        {
            query = query.Where(o => o.SupplierId == supplierId);
        }

        if (request.Status is { } status)
        {
            query = query.Where(o => o.Status == status);
        }

        int total = await query.CountAsync(cancellationToken);
        List<PurchaseOrderDto> items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(PurchaseOrderDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<PurchaseOrderDto>>.Success(
            new PagedResult<PurchaseOrderDto>(items, pageNumber, pageSize, total));
    }
}
