using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Products.Commands.DeleteProduct;

/// <summary>Deletes a product (soft delete).</summary>
public sealed record DeleteProductCommand(Guid Id) : IRequest<Result>;
