using MahamayaTraderERP.Application.Purchases.Commands;
using MahamayaTraderERP.Application.Sales.Commands;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Tests.Offline;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Business;

/// <summary>Covers purchase/sales order status transitions and their stock effects.</summary>
public class OrderWorkflowTests : OfflineTestBase
{
    private async Task<Guid> SeedProductAsync(string sku, int stock)
    {
        await using var db = CreateContext();
        var categoryId = Guid.NewGuid();
        db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = $"Cat-{sku}" });
        var product = new Product
        {
            Name = $"Product {sku}", Sku = sku, UnitOfMeasure = "pcs",
            ProductCategoryId = categoryId, StockQuantity = stock, CostPrice = 7m, UnitPrice = 12m
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    private async Task<Guid> SeedSupplierAsync()
    {
        await using var db = CreateContext();
        var s = new Supplier { Name = "S" };
        db.Suppliers.Add(s);
        await db.SaveChangesAsync();
        return s.Id;
    }

    private async Task<Guid> SeedCustomerAsync()
    {
        await using var db = CreateContext();
        var c = new Customer { Name = "C" };
        db.Customers.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    private async Task<Guid> CreatePoAsync(Guid supplierId, Guid productId, int qty, decimal price)
    {
        await using var db = CreateContext();
        var result = await new CreatePurchaseOrderCommandHandler(db).Handle(
            new CreatePurchaseOrderCommand(supplierId, null, null,
                new[] { new PurchaseOrderLineInput(productId, qty, price) }), default);
        return result.Value;
    }

    private async Task<Guid> CreateSoAsync(Guid customerId, Guid productId, int qty, decimal price)
    {
        await using var db = CreateContext();
        var result = await new CreateSalesOrderCommandHandler(db).Handle(
            new CreateSalesOrderCommand(customerId, null,
                new[] { new SalesOrderLineInput(productId, qty, price) }), default);
        return result.Value;
    }

    [Fact]
    public async Task PurchaseOrder_ApproveThenReceive_StocksIn()
    {
        Guid productId = await SeedProductAsync("PO-RX", stock: 10);
        Guid poId = await CreatePoAsync(await SeedSupplierAsync(), productId, qty: 8, price: 5m);

        await using (var db = CreateContext())
            Assert.True((await new ApprovePurchaseOrderCommandHandler(db).Handle(new ApprovePurchaseOrderCommand(poId), default)).IsSuccess);

        await using (var db = CreateContext())
            Assert.True((await new ReceivePurchaseOrderCommandHandler(db).Handle(new ReceivePurchaseOrderCommand(poId), default)).IsSuccess);

        await using (var verify = CreateContext())
        {
            Assert.Equal(18, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Equal(PurchaseOrderStatus.Received, (await verify.PurchaseOrders.SingleAsync(o => o.Id == poId)).Status);
            var ledger = await verify.InventoryTransactions.SingleAsync();
            Assert.Equal(InventoryTransactionType.StockIn, ledger.Type);
            Assert.Equal(8, ledger.QuantityChange);
        }
    }

    [Fact]
    public async Task PurchaseOrder_ReceiveWithoutApproval_Fails()
    {
        Guid productId = await SeedProductAsync("PO-NOAPP", stock: 0);
        Guid poId = await CreatePoAsync(await SeedSupplierAsync(), productId, qty: 5, price: 1m);

        await using var db = CreateContext();
        Result result = await new ReceivePurchaseOrderCommandHandler(db).Handle(new ReceivePurchaseOrderCommand(poId), default);

        Assert.True(result.IsFailure);
        Assert.Equal(0, (await db.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
    }

    [Fact]
    public async Task SalesOrder_ConfirmThenFulfill_StocksOut()
    {
        Guid productId = await SeedProductAsync("SO-FX", stock: 20);
        Guid soId = await CreateSoAsync(await SeedCustomerAsync(), productId, qty: 6, price: 12m);

        await using (var db = CreateContext())
            Assert.True((await new ConfirmSalesOrderCommandHandler(db).Handle(new ConfirmSalesOrderCommand(soId), default)).IsSuccess);

        await using (var db = CreateContext())
            Assert.True((await new FulfillSalesOrderCommandHandler(db).Handle(new FulfillSalesOrderCommand(soId), default)).IsSuccess);

        await using (var verify = CreateContext())
        {
            Assert.Equal(14, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Equal(SalesOrderStatus.Fulfilled, (await verify.SalesOrders.SingleAsync(o => o.Id == soId)).Status);
            var ledger = await verify.InventoryTransactions.SingleAsync();
            Assert.Equal(InventoryTransactionType.StockOut, ledger.Type);
            Assert.Equal(-6, ledger.QuantityChange);
        }
    }

    [Fact]
    public async Task SalesOrder_FulfillWithInsufficientStock_Fails_AndLeavesStockUnchanged()
    {
        Guid productId = await SeedProductAsync("SO-SHORT", stock: 2);
        Guid soId = await CreateSoAsync(await SeedCustomerAsync(), productId, qty: 10, price: 12m);

        await using (var db = CreateContext())
            await new ConfirmSalesOrderCommandHandler(db).Handle(new ConfirmSalesOrderCommand(soId), default);

        await using (var db = CreateContext())
        {
            Result result = await new FulfillSalesOrderCommandHandler(db).Handle(new FulfillSalesOrderCommand(soId), default);
            Assert.True(result.IsFailure);
        }

        await using (var verify = CreateContext())
        {
            Assert.Equal(2, (await verify.Products.SingleAsync(p => p.Id == productId)).StockQuantity);
            Assert.Empty(await verify.InventoryTransactions.ToListAsync());
            Assert.Equal(SalesOrderStatus.Confirmed, (await verify.SalesOrders.SingleAsync(o => o.Id == soId)).Status);
        }
    }

    [Fact]
    public async Task SalesOrder_CannotCancelAfterFulfilled()
    {
        Guid productId = await SeedProductAsync("SO-CXL", stock: 5);
        Guid soId = await CreateSoAsync(await SeedCustomerAsync(), productId, qty: 1, price: 1m);

        await using (var db = CreateContext())
            await new ConfirmSalesOrderCommandHandler(db).Handle(new ConfirmSalesOrderCommand(soId), default);
        await using (var db = CreateContext())
            await new FulfillSalesOrderCommandHandler(db).Handle(new FulfillSalesOrderCommand(soId), default);

        await using (var db = CreateContext())
        {
            Result result = await new CancelSalesOrderCommandHandler(db).Handle(new CancelSalesOrderCommand(soId), default);
            Assert.True(result.IsFailure);
        }
    }
}
