using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Products.Commands.CreateProduct;

/// <summary>Handles <see cref="CreateProductCommand"/>.</summary>
public sealed class CreateProductCommandHandler
    : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    private readonly IApplicationDbContext _context;

    /// <summary>Initializes a new instance of the <see cref="CreateProductCommandHandler"/> class.</summary>
    public CreateProductCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        bool categoryExists = await _context.ProductCategories
            .AnyAsync(c => c.Id == request.ProductCategoryId, cancellationToken);
        if (!categoryExists)
        {
            return Result<Guid>.Failure($"Category '{request.ProductCategoryId}' was not found.");
        }

        if (request.BrandId is { } brandId &&
            !await _context.Brands.AnyAsync(b => b.Id == brandId, cancellationToken))
        {
            return Result<Guid>.Failure($"Brand '{brandId}' was not found.");
        }

        bool skuTaken = await _context.Products
            .AnyAsync(p => p.Sku == request.Sku, cancellationToken);
        if (skuTaken)
        {
            return Result<Guid>.Failure($"A product with SKU '{request.Sku}' already exists.");
        }

        var product = new Product
        {
            Name = request.Name,
            Sku = request.Sku,
            Description = request.Description,
            UnitOfMeasure = request.UnitOfMeasure,
            UnitPrice = request.UnitPrice,
            CostPrice = request.CostPrice,
            StockQuantity = request.StockQuantity,
            ReorderLevel = request.ReorderLevel,
            ProductCategoryId = request.ProductCategoryId,
            BrandId = request.BrandId
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(product.Id);
    }
}
