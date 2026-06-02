using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Products.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Products.Queries.SearchProducts;

/// <summary>Handles <see cref="SearchProductsQuery"/>.</summary>
public sealed class SearchProductsQueryHandler
    : IRequestHandler<SearchProductsQuery, Result<PagedResult<ProductDto>>>
{
    private const int MaxPageSize = 100;

    private readonly IApplicationDbContext _context;

    /// <summary>Initializes a new instance of the <see cref="SearchProductsQueryHandler"/> class.</summary>
    public SearchProductsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<ProductDto>>> Handle(
        SearchProductsQuery request,
        CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<Product> query = _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            // Provider-agnostic, case-insensitive contains (translates to lower(col) LIKE ...).
            string term = request.SearchTerm.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term));
        }

        if (request.ProductCategoryId is { } categoryId)
        {
            query = query.Where(p => p.ProductCategoryId == categoryId);
        }

        if (request.BrandId is { } brandId)
        {
            query = query.Where(p => p.BrandId == brandId);
        }

        if (request.IsActive is { } isActive)
        {
            query = query.Where(p => p.IsActive == isActive);
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<ProductDto> items = await query
            .OrderBy(p => p.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(ProductDto.Projection)
            .ToListAsync(cancellationToken);

        var page = new PagedResult<ProductDto>(items, pageNumber, pageSize, totalCount);
        return Result<PagedResult<ProductDto>>.Success(page);
    }
}
