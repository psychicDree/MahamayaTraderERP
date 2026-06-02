using MahamayaTraderERP.Application.Products.Common;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Products.Queries.GetProductById;

/// <summary>Retrieves a single product by its identifier.</summary>
public sealed record GetProductByIdQuery(Guid Id) : IRequest<Result<ProductDto>>;
