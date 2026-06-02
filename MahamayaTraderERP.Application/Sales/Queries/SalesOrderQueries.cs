using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Sales.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Sales.Queries;

/// <summary>Retrieves a single sales order (with lines) by id.</summary>
public sealed record GetSalesOrderByIdQuery(Guid Id) : IRequest<Result<SalesOrderDto>>;

/// <summary>Lists sales orders, optionally filtered by customer or status, paginated.</summary>
public sealed record GetSalesOrdersQuery(
    Guid? CustomerId = null,
    SalesOrderStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<SalesOrderDto>>>;

/// <summary>Handles <see cref="GetSalesOrderByIdQuery"/>.</summary>
public sealed class GetSalesOrderByIdQueryHandler
    : IRequestHandler<GetSalesOrderByIdQuery, Result<SalesOrderDto>>
{
    private readonly IApplicationDbContext _context;

    public GetSalesOrderByIdQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<SalesOrderDto>> Handle(
        GetSalesOrderByIdQuery request, CancellationToken cancellationToken)
    {
        SalesOrderDto? order = await _context.SalesOrders
            .AsNoTracking()
            .Where(o => o.Id == request.Id)
            .Select(SalesOrderDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return order is null
            ? Result<SalesOrderDto>.Failure($"Sales order '{request.Id}' was not found.")
            : Result<SalesOrderDto>.Success(order);
    }
}

/// <summary>Handles <see cref="GetSalesOrdersQuery"/>.</summary>
public sealed class GetSalesOrdersQueryHandler
    : IRequestHandler<GetSalesOrdersQuery, Result<PagedResult<SalesOrderDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public GetSalesOrdersQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<SalesOrderDto>>> Handle(
        GetSalesOrdersQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<SalesOrder> query = _context.SalesOrders.AsNoTracking();

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(o => o.CustomerId == customerId);
        }

        if (request.Status is { } status)
        {
            query = query.Where(o => o.Status == status);
        }

        int total = await query.CountAsync(cancellationToken);
        List<SalesOrderDto> items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(SalesOrderDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<SalesOrderDto>>.Success(
            new PagedResult<SalesOrderDto>(items, pageNumber, pageSize, total));
    }
}
