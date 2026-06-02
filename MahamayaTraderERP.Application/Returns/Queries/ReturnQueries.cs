using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Returns.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Returns.Queries;

/// <summary>Retrieves a single return (with lines) by id.</summary>
public sealed record GetReturnByIdQuery(Guid Id) : IRequest<Result<ReturnDto>>;

/// <summary>Lists returns, optionally filtered by type or status, paginated.</summary>
public sealed record GetReturnsQuery(
    ReturnType? Type = null,
    ReturnStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<ReturnDto>>>;

/// <summary>Handles <see cref="GetReturnByIdQuery"/>.</summary>
public sealed class GetReturnByIdQueryHandler : IRequestHandler<GetReturnByIdQuery, Result<ReturnDto>>
{
    private readonly IApplicationDbContext _context;

    public GetReturnByIdQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<ReturnDto>> Handle(GetReturnByIdQuery request, CancellationToken cancellationToken)
    {
        ReturnDto? dto = await _context.Returns
            .AsNoTracking()
            .Where(r => r.Id == request.Id)
            .Select(ReturnDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return dto is null
            ? Result<ReturnDto>.Failure($"Return '{request.Id}' was not found.")
            : Result<ReturnDto>.Success(dto);
    }
}

/// <summary>Handles <see cref="GetReturnsQuery"/>.</summary>
public sealed class GetReturnsQueryHandler : IRequestHandler<GetReturnsQuery, Result<PagedResult<ReturnDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public GetReturnsQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<ReturnDto>>> Handle(
        GetReturnsQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<ReturnOrder> query = _context.Returns.AsNoTracking();

        if (request.Type is { } type)
        {
            query = query.Where(r => r.Type == type);
        }

        if (request.Status is { } status)
        {
            query = query.Where(r => r.Status == status);
        }

        int total = await query.CountAsync(cancellationToken);
        List<ReturnDto> items = await query
            .OrderByDescending(r => r.ReturnDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(ReturnDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<ReturnDto>>.Success(
            new PagedResult<ReturnDto>(items, pageNumber, pageSize, total));
    }
}
