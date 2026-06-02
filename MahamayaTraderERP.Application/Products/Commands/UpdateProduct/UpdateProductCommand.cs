using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Products.Commands.UpdateProduct;

/// <summary>Updates an existing product.</summary>
public sealed record UpdateProductCommand(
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
    Guid? BrandId) : IRequest<Result>;
