using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Products.Commands.UpdateProduct;

/// <summary>Handles <see cref="UpdateProductCommand"/>.</summary>
public sealed class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, Result>
{
    private readonly IApplicationDbContext _context;

    /// <summary>Initializes a new instance of the <see cref="UpdateProductCommandHandler"/> class.</summary>
    public UpdateProductCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product is null)
        {
            return Result.Failure($"Product '{request.Id}' was not found.");
        }

        bool categoryExists = await _context.ProductCategories
            .AnyAsync(c => c.Id == request.ProductCategoryId, cancellationToken);
        if (!categoryExists)
        {
            return Result.Failure($"Category '{request.ProductCategoryId}' was not found.");
        }

        if (request.BrandId is { } brandId &&
            !await _context.Brands.AnyAsync(b => b.Id == brandId, cancellationToken))
        {
            return Result.Failure($"Brand '{brandId}' was not found.");
        }

        bool skuTaken = await _context.Products
            .AnyAsync(p => p.Sku == request.Sku && p.Id != request.Id, cancellationToken);
        if (skuTaken)
        {
            return Result.Failure($"A product with SKU '{request.Sku}' already exists.");
        }

        product.Name = request.Name;
        product.Sku = request.Sku;
        product.Description = request.Description;
        product.UnitOfMeasure = request.UnitOfMeasure;
        product.UnitPrice = request.UnitPrice;
        product.CostPrice = request.CostPrice;
        product.StockQuantity = request.StockQuantity;
        product.ReorderLevel = request.ReorderLevel;
        product.IsActive = request.IsActive;
        product.ProductCategoryId = request.ProductCategoryId;
        product.BrandId = request.BrandId;

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
