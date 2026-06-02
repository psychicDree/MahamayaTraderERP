using MahamayaTraderERP.Application.Returns.Commands;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Tests.Offline;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Business;

/// <summary>Covers customer/supplier returns and their stock reconciliation on approval.</summary>
public class ReturnsTests : OfflineTestBase
{
    private async Task<Guid> SeedProductAsync(string sku, int stock)
    {
        await using var db = CreateContext();
        var categoryId = Guid.NewGuid();
        db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = $"Cat-{sku}" });
        var product = new Product
        {
            Name = $"Product {sku}", Sku = sku, UnitOfMeasure = "pcs",
            ProductCategoryId = categoryId, StockQuantity = stock, CostPrice = 5m, UnitPrice = 9m
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    private async Task<Guid> SeedCustomerAsync()
    {
        await using var db = CreateContext();
        var c = new Customer { Name = "C" };
        db.Customers.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    private async Task<Guid> SeedSupplierAsync()
    {
        await using var db = CreateContext();
        var s = new Supplier { Name = "S" };
        db.Suppliers.Add(s);
        await db.SaveChangesAsync();
        return s.Id;
    }

    private async Task<Guid> CreateReturnAsync(CreateReturnCommand command)
    {
        await using var db = CreateContext();
        Result<Guid> result = await new CreateReturnCommandHandler(db).Handle(command, default);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    [Fact]
    public async Task CustomerReturn_GoodCondition_RestocksOnApproval()
    {
        Guid productId = await SeedProductAsync("RET-GOOD", stock: 10);
        Guid customerId = await SeedCustomerAsync();
        Guid id = await CreateReturnAsync(new CreateReturnCommand(
            ReturnType.Customer, customerId, null, null, null, "Wrong item",
            new[] { new ReturnLineInput(productId, 3, 9m, ReturnLineCondition.Good) }));

        await using (var db = CreateContext())
            Assert.True((await new ApproveReturnCommandHandler(db).Handle(new ApproveReturnCommand(id), default)).IsSuccess);

        await using (var verify = CreateContext())
        {
            Assert.Equal(13, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Equal(InventoryTransactionType.StockIn, (await verify.InventoryTransactions.SingleAsync()).Type);
            Assert.Equal(ReturnStatus.Approved, (await verify.Returns.SingleAsync(r => r.Id == id)).Status);
        }
    }

    [Fact]
    public async Task CustomerReturn_Damaged_DoesNotRestock()
    {
        Guid productId = await SeedProductAsync("RET-DMG", stock: 10);
        Guid customerId = await SeedCustomerAsync();
        Guid id = await CreateReturnAsync(new CreateReturnCommand(
            ReturnType.Customer, customerId, null, null, null, "Damaged in transit",
            new[] { new ReturnLineInput(productId, 4, 9m, ReturnLineCondition.Damaged) }));

        await using (var db = CreateContext())
            Assert.True((await new ApproveReturnCommandHandler(db).Handle(new ApproveReturnCommand(id), default)).IsSuccess);

        await using (var verify = CreateContext())
        {
            // Damaged goods are written off — stock unchanged, no ledger entry.
            Assert.Equal(10, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Empty(await verify.InventoryTransactions.ToListAsync());
            Assert.Equal(ReturnStatus.Approved, (await verify.Returns.SingleAsync(r => r.Id == id)).Status);
        }
    }

    [Fact]
    public async Task SupplierReturn_ShipsStockOutOnApproval()
    {
        Guid productId = await SeedProductAsync("RET-SUP", stock: 10);
        Guid supplierId = await SeedSupplierAsync();
        Guid id = await CreateReturnAsync(new CreateReturnCommand(
            ReturnType.Supplier, null, supplierId, null, null, "Defective batch",
            new[] { new ReturnLineInput(productId, 6, 5m, ReturnLineCondition.Damaged) }));

        await using (var db = CreateContext())
            Assert.True((await new ApproveReturnCommandHandler(db).Handle(new ApproveReturnCommand(id), default)).IsSuccess);

        await using (var verify = CreateContext())
        {
            Assert.Equal(4, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Equal(InventoryTransactionType.StockOut, (await verify.InventoryTransactions.SingleAsync()).Type);
        }
    }

    [Fact]
    public async Task SupplierReturn_InsufficientStock_Fails()
    {
        Guid productId = await SeedProductAsync("RET-SHORT", stock: 2);
        Guid supplierId = await SeedSupplierAsync();
        Guid id = await CreateReturnAsync(new CreateReturnCommand(
            ReturnType.Supplier, null, supplierId, null, null, null,
            new[] { new ReturnLineInput(productId, 5, 5m, ReturnLineCondition.Good) }));

        await using var db = CreateContext();
        Result result = await new ApproveReturnCommandHandler(db).Handle(new ApproveReturnCommand(id), default);

        Assert.True(result.IsFailure);
        Assert.Equal(2, (await db.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
        Assert.Empty(await db.InventoryTransactions.ToListAsync());
    }

    [Fact]
    public async Task Reject_LeavesStockUnchanged_AndCannotApproveAfterwards()
    {
        Guid productId = await SeedProductAsync("RET-REJ", stock: 10);
        Guid customerId = await SeedCustomerAsync();
        Guid id = await CreateReturnAsync(new CreateReturnCommand(
            ReturnType.Customer, customerId, null, null, null, null,
            new[] { new ReturnLineInput(productId, 3, 9m, ReturnLineCondition.Good) }));

        await using (var db = CreateContext())
            Assert.True((await new RejectReturnCommandHandler(db).Handle(new RejectReturnCommand(id), default)).IsSuccess);

        await using (var db = CreateContext())
        {
            Result approve = await new ApproveReturnCommandHandler(db).Handle(new ApproveReturnCommand(id), default);
            Assert.True(approve.IsFailure);
        }

        await using (var verify = CreateContext())
        {
            Assert.Equal(10, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Equal(ReturnStatus.Rejected, (await verify.Returns.SingleAsync(r => r.Id == id)).Status);
        }
    }
}
