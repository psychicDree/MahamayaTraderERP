using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Products.Common;

/// <summary>A read model describing a product and its related names.</summary>
public sealed record ProductDto(
    Guid Id,
    string Name,
    string Sku,
    string? Description,
    string UnitOfMeasure,
    decimal UnitPrice,
    decimal CostPrice,
    int StockQuantity,
    int ReorderLevel,
    bool IsActive,
    Guid ProductCategoryId,
    string? ProductCategoryName,
    Guid? BrandId,
    string? BrandName)
{
    /// <summary>
    /// An EF Core-translatable projection from <see cref="Product"/> to
    /// <see cref="ProductDto"/>, usable directly in <c>IQueryable.Select</c>.
    /// </summary>
    public static readonly Expression<Func<Product, ProductDto>> Projection = p => new ProductDto(
        p.Id,
        p.Name,
        p.Sku,
        p.Description,
        p.UnitOfMeasure,
        p.UnitPrice,
        p.CostPrice,
        p.StockQuantity,
        p.ReorderLevel,
        p.IsActive,
        p.ProductCategoryId,
        p.ProductCategory != null ? p.ProductCategory.Name : null,
        p.BrandId,
        p.Brand != null ? p.Brand.Name : null);
}
