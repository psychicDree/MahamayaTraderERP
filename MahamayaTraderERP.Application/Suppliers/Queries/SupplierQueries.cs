using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Suppliers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Suppliers.Queries;

/// <summary>Retrieves a single supplier by id.</summary>
public sealed record GetSupplierByIdQuery(Guid Id) : IRequest<Result<SupplierDto>>;

/// <summary>Searches suppliers with optional text filter and pagination.</summary>
public sealed record SearchSuppliersQuery(
    string? SearchTerm = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<SupplierDto>>>;

/// <summary>Handles <see cref="GetSupplierByIdQuery"/>.</summary>
public sealed class GetSupplierByIdQueryHandler : IRequestHandler<GetSupplierByIdQuery, Result<SupplierDto>>
{
    private readonly IApplicationDbContext _context;

    public GetSupplierByIdQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<SupplierDto>> Handle(GetSupplierByIdQuery request, CancellationToken cancellationToken)
    {
        SupplierDto? supplier = await _context.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == request.Id)
            .Select(SupplierDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return supplier is null
            ? Result<SupplierDto>.Failure($"Supplier '{request.Id}' was not found.")
            : Result<SupplierDto>.Success(supplier);
    }
}

/// <summary>Handles <see cref="SearchSuppliersQuery"/>.</summary>
public sealed class SearchSuppliersQueryHandler
    : IRequestHandler<SearchSuppliersQuery, Result<PagedResult<SupplierDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public SearchSuppliersQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<SupplierDto>>> Handle(
        SearchSuppliersQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<Supplier> query = _context.Suppliers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            string term = request.SearchTerm.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(term) ||
                (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(term)));
        }

        if (request.IsActive is { } isActive)
        {
            query = query.Where(s => s.IsActive == isActive);
        }

        int total = await query.CountAsync(cancellationToken);
        List<SupplierDto> items = await query
            .OrderBy(s => s.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(SupplierDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<SupplierDto>>.Success(
            new PagedResult<SupplierDto>(items, pageNumber, pageSize, total));
    }
}
