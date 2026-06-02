using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Products.Common;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Products.Queries.SearchProducts;

/// <summary>
/// Searches products with optional filters and returns a paginated result.
/// </summary>
/// <param name="SearchTerm">Optional text matched against product name and SKU.</param>
/// <param name="ProductCategoryId">Optional category filter.</param>
/// <param name="BrandId">Optional brand filter.</param>
/// <param name="IsActive">Optional active-state filter.</param>
/// <param name="PageNumber">The 1-based page number (defaults to 1).</param>
/// <param name="PageSize">The page size (defaults to 20, capped at 100).</param>
public sealed record SearchProductsQuery(
    string? SearchTerm = null,
    Guid? ProductCategoryId = null,
    Guid? BrandId = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<ProductDto>>>;
