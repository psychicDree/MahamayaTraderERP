using MahamayaTraderERP.Application.Customers.Commands;
using MahamayaTraderERP.Application.Inventory.Commands;
using MahamayaTraderERP.Application.Purchases.Commands;
using MahamayaTraderERP.Application.Sales.Commands;
using MahamayaTraderERP.Application.Suppliers.Commands;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Tests.Offline;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Business;

/// <summary>
/// Exercises the business-module handlers against the SQLite <c>LocalDbContext</c>,
/// which implements <c>IApplicationDbContext</c>, so the provider-agnostic logic runs
/// in-memory.
/// </summary>
public class BusinessModulesTests : OfflineTestBase
{
    private async Task<Guid> SeedProductAsync(string sku, int stock = 0)
    {
        await using var db = CreateContext();
        var categoryId = Guid.NewGuid();
        db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = $"Cat-{sku}" });
        var product = new Product
        {
            Name = $"Product {sku}", Sku = sku, UnitOfMeasure = "pcs",
            ProductCategoryId = categoryId, StockQuantity = stock
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    [Fact]
    public async Task CreateSupplier_PersistsAndReturnsId()
    {
        await using var db = CreateContext();
        Result<Guid> result = await new CreateSupplierCommandHandler(db).Handle(
            new CreateSupplierCommand("Acme Hardware", "Ravi", "ravi@acme.com", null, null, "GST123", 0), default);

        Assert.True(result.IsSuccess);
        Assert.True(await db.Suppliers.AnyAsync(s => s.Id == result.Value));
    }

    [Fact]
    public async Task CreateCustomer_PersistsAndReturnsId()
    {
        await using var db = CreateContext();
        Result<Guid> result = await new CreateCustomerCommandHandler(db).Handle(
            new CreateCustomerCommand("Builder Co", null, null, null, null, CreditLimit: 5000, OpeningBalance: 0), default);

        Assert.True(result.IsSuccess);
        Assert.True(await db.Customers.AnyAsync(c => c.Id == result.Value));
    }

    [Fact]
    public async Task RecordInventoryTransaction_StockIn_IncreasesStockAndLogsLedger()
    {
        Guid productId = await SeedProductAsync("SKU-IN", stock: 10);

        await using (var db = CreateContext())
        {
            Result<Guid> result = await new RecordInventoryTransactionCommandHandler(db).Handle(
                new RecordInventoryTransactionCommand(productId, InventoryTransactionType.StockIn, 5), default);
            Assert.True(result.IsSuccess);
        }

        await using (var verify = CreateContext())
        {
            Assert.Equal(15, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            var txn = await verify.InventoryTransactions.SingleAsync();
            Assert.Equal(5, txn.QuantityChange);
            Assert.Equal(15, txn.ResultingQuantity);
        }
    }

    [Fact]
    public async Task RecordInventoryTransaction_StockOut_BeyondOnHand_Fails()
    {
        Guid productId = await SeedProductAsync("SKU-OUT", stock: 3);

        await using var db = CreateContext();
        Result<Guid> result = await new RecordInventoryTransactionCommandHandler(db).Handle(
            new RecordInventoryTransactionCommand(productId, InventoryTransactionType.StockOut, 10), default);

        Assert.True(result.IsFailure);
        Assert.Equal(3, (await db.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
        Assert.Empty(await db.InventoryTransactions.ToListAsync());
    }

    [Fact]
    public async Task CreatePurchaseOrder_ComputesLineAndOrderTotals()
    {
        Guid productId = await SeedProductAsync("SKU-PO");
        Guid supplierId;
        await using (var seed = CreateContext())
        {
            var supplier = new Supplier { Name = "Supplier A" };
            seed.Suppliers.Add(supplier);
            await seed.SaveChangesAsync();
            supplierId = supplier.Id;
        }

        Guid orderId;
        await using (var db = CreateContext())
        {
            Result<Guid> result = await new CreatePurchaseOrderCommandHandler(db).Handle(
                new CreatePurchaseOrderCommand(supplierId, null, null,
                    new[] { new PurchaseOrderLineInput(productId, 4, 25.50m) }), default);
            Assert.True(result.IsSuccess);
            orderId = result.Value;
        }

        await using (var verify = CreateContext())
        {
            var order = await verify.PurchaseOrders.Include(o => o.Lines).SingleAsync(o => o.Id == orderId);
            Assert.Equal(102.00m, order.TotalAmount);
            Assert.Equal(102.00m, order.Lines.Single().LineTotal);
            Assert.StartsWith("PO-", order.OrderNumber);
        }
    }

    [Fact]
    public async Task CreateSalesOrder_ComputesTotal()
    {
        Guid productId = await SeedProductAsync("SKU-SO");
        Guid customerId;
        await using (var seed = CreateContext())
        {
            var customer = new Customer { Name = "Customer A" };
            seed.Customers.Add(customer);
            await seed.SaveChangesAsync();
            customerId = customer.Id;
        }

        await using var db = CreateContext();
        Result<Guid> result = await new CreateSalesOrderCommandHandler(db).Handle(
            new CreateSalesOrderCommand(customerId, null,
                new[] { new SalesOrderLineInput(productId, 3, 10m), new SalesOrderLineInput(productId, 2, 5m) }), default);

        Assert.True(result.IsSuccess);
        var order = await db.SalesOrders.Include(o => o.Lines).SingleAsync(o => o.Id == result.Value);
        Assert.Equal(40m, order.TotalAmount);
        Assert.Equal(2, order.Lines.Count);
    }

    [Fact]
    public async Task CreatePurchaseOrder_UnknownSupplier_Fails()
    {
        Guid productId = await SeedProductAsync("SKU-BADSUP");

        await using var db = CreateContext();
        Result<Guid> result = await new CreatePurchaseOrderCommandHandler(db).Handle(
            new CreatePurchaseOrderCommand(Guid.NewGuid(), null, null,
                new[] { new PurchaseOrderLineInput(productId, 1, 1m) }), default);

        Assert.True(result.IsFailure);
    }
}
