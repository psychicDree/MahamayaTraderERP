using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Products.Commands.CreateProduct;

/// <summary>Creates a new product and returns its identifier.</summary>
public sealed record CreateProductCommand(
    string Name,
    string Sku,
    string? Description,
    string UnitOfMeasure,
    decimal UnitPrice,
    decimal CostPrice,
    int StockQuantity,
    int ReorderLevel,
    Guid ProductCategoryId,
    Guid? BrandId) : IRequest<Result<Guid>>;
