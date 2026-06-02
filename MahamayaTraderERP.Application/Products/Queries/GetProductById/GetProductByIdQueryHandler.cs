using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Products.Common;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Products.Queries.GetProductById;

/// <summary>Handles <see cref="GetProductByIdQuery"/>.</summary>
public sealed class GetProductByIdQueryHandler
    : IRequestHandler<GetProductByIdQuery, Result<ProductDto>>
{
    private readonly IApplicationDbContext _context;

    /// <summary>Initializes a new instance of the <see cref="GetProductByIdQueryHandler"/> class.</summary>
    public GetProductByIdQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Result<ProductDto>> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        ProductDto? product = await _context.Products
            .AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(ProductDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return product is null
            ? Result<ProductDto>.Failure($"Product '{request.Id}' was not found.")
            : Result<ProductDto>.Success(product);
    }
}
