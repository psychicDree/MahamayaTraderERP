using MahamayaTraderERP.Application.Ledgers.Common;
using MahamayaTraderERP.Application.Ledgers.Queries;
using MahamayaTraderERP.Application.Payments.Commands;
using MahamayaTraderERP.Application.Purchases.Commands;
using MahamayaTraderERP.Application.Returns.Commands;
using MahamayaTraderERP.Application.Sales.Commands;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Tests.Offline;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Business;

/// <summary>End-to-end ledger behaviour: sales, purchases, returns, and manual payments.</summary>
public class LedgerTests : OfflineTestBase
{
    private async Task<Guid> SeedProductAsync(int stock = 100)
    {
        await using var db = CreateContext();
        var categoryId = Guid.NewGuid();
        db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = $"Cat-{Guid.NewGuid():N}" });
        var product = new Product
        {
            Name = "P", Sku = $"SKU-{Guid.NewGuid():N}", UnitOfMeasure = "pcs",
            ProductCategoryId = categoryId, StockQuantity = stock, CostPrice = 5m, UnitPrice = 100m
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    private async Task<Guid> SeedCustomerAsync(decimal opening = 0)
    {
        await using var db = CreateContext();
        var c = new Customer { Name = "Cust", OpeningBalance = opening };
        db.Customers.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    private async Task<Guid> SeedSupplierAsync()
    {
        await using var db = CreateContext();
        var s = new Supplier { Name = "Sup" };
        db.Suppliers.Add(s);
        await db.SaveChangesAsync();
        return s.Id;
    }

    private async Task FulfillSaleAsync(Guid customerId, Guid productId, int qty, decimal price)
    {
        Guid soId;
        await using (var db = CreateContext())
            soId = (await new CreateSalesOrderCommandHandler(db).Handle(
                new CreateSalesOrderCommand(customerId, null, new[] { new SalesOrderLineInput(productId, qty, price) }), default)).Value;
        await using (var db = CreateContext())
            await new ConfirmSalesOrderCommandHandler(db).Handle(new ConfirmSalesOrderCommand(soId), default);
        await using (var db = CreateContext())
            await new FulfillSalesOrderCommandHandler(db).Handle(new FulfillSalesOrderCommand(soId), default);
    }

    [Fact]
    public async Task CustomerLedger_SaleThenPayment_ComputesOutstanding()
    {
        Guid productId = await SeedProductAsync();
        Guid customerId = await SeedCustomerAsync();

        await FulfillSaleAsync(customerId, productId, qty: 2, price: 100m); // +200 receivable

        await using (var db = CreateContext())
        {
            var pay = await new RecordPaymentCommandHandler(db).Handle(
                new RecordPaymentCommand(PartyType.Customer, customerId, 50m, PaymentMethod.Cash), default);
            Assert.True(pay.IsSuccess);
        }

        await using (var db = CreateContext())
        {
            Result<LedgerDto> ledger = await new GetCustomerLedgerQueryHandler(db)
                .Handle(new GetCustomerLedgerQuery(customerId), default);

            Assert.True(ledger.IsSuccess);
            Assert.Equal(150m, ledger.Value.OutstandingBalance); // 200 sale - 50 payment
            Assert.Equal(2, ledger.Value.Lines.Count);
        }
    }

    [Fact]
    public async Task CustomerLedger_IncludesOpeningBalance()
    {
        Guid customerId = await SeedCustomerAsync(opening: 75m);

        await using var db = CreateContext();
        Result<LedgerDto> ledger = await new GetCustomerLedgerQueryHandler(db)
            .Handle(new GetCustomerLedgerQuery(customerId), default);

        Assert.True(ledger.IsSuccess);
        Assert.Equal(75m, ledger.Value.OutstandingBalance);
        Assert.Empty(ledger.Value.Lines);
    }

    [Fact]
    public async Task CustomerReturn_CreditsLedger()
    {
        Guid productId = await SeedProductAsync();
        Guid customerId = await SeedCustomerAsync();
        await FulfillSaleAsync(customerId, productId, qty: 3, price: 100m); // +300

        Guid returnId;
        await using (var db = CreateContext())
            returnId = (await new CreateReturnCommandHandler(db).Handle(
                new CreateReturnCommand(ReturnType.Customer, customerId, null, null, null, "n",
                    new[] { new ReturnLineInput(productId, 1, 100m, ReturnLineCondition.Good) }), default)).Value;
        await using (var db = CreateContext())
            await new ApproveReturnCommandHandler(db).Handle(new ApproveReturnCommand(returnId), default);

        await using (var verify = CreateContext())
        {
            Result<LedgerDto> ledger = await new GetCustomerLedgerQueryHandler(verify)
                .Handle(new GetCustomerLedgerQuery(customerId), default);
            Assert.Equal(200m, ledger.Value.OutstandingBalance); // 300 - 100 return credit
        }
    }

    [Fact]
    public async Task SupplierLedger_PurchaseThenPayment_ComputesPayable()
    {
        Guid productId = await SeedProductAsync();
        Guid supplierId = await SeedSupplierAsync();

        Guid poId;
        await using (var db = CreateContext())
            poId = (await new CreatePurchaseOrderCommandHandler(db).Handle(
                new CreatePurchaseOrderCommand(supplierId, null, null, new[] { new PurchaseOrderLineInput(productId, 4, 25m) }), default)).Value;
        await using (var db = CreateContext())
            await new ApprovePurchaseOrderCommandHandler(db).Handle(new ApprovePurchaseOrderCommand(poId), default);
        await using (var db = CreateContext())
            await new ReceivePurchaseOrderCommandHandler(db).Handle(new ReceivePurchaseOrderCommand(poId), default); // +100 payable

        await using (var db = CreateContext())
            await new RecordPaymentCommandHandler(db).Handle(
                new RecordPaymentCommand(PartyType.Supplier, supplierId, 30m, PaymentMethod.BankTransfer), default);

        await using (var verify = CreateContext())
        {
            Result<LedgerDto> ledger = await new GetSupplierLedgerQueryHandler(verify)
                .Handle(new GetSupplierLedgerQuery(supplierId), default);
            Assert.Equal(70m, ledger.Value.OutstandingBalance); // 100 - 30
        }
    }

    [Fact]
    public async Task Receivables_ListsCustomersWithBalance()
    {
        Guid productId = await SeedProductAsync();
        Guid customerId = await SeedCustomerAsync();
        await FulfillSaleAsync(customerId, productId, qty: 1, price: 100m);

        await using var db = CreateContext();
        Result<IReadOnlyList<OutstandingPartyDto>> result =
            await new GetReceivablesQueryHandler(db).Handle(new GetReceivablesQuery(), default);

        Assert.True(result.IsSuccess);
        OutstandingPartyDto entry = Assert.Single(result.Value);
        Assert.Equal(customerId, entry.PartyId);
        Assert.Equal(100m, entry.Outstanding);
    }

    [Fact]
    public async Task RecordPayment_UnknownParty_Fails()
    {
        await using var db = CreateContext();
        Result<Guid> result = await new RecordPaymentCommandHandler(db).Handle(
            new RecordPaymentCommand(PartyType.Customer, Guid.NewGuid(), 10m, PaymentMethod.Cash), default);

        Assert.True(result.IsFailure);
        Assert.Empty(await db.Payments.ToListAsync());
        Assert.Empty(await db.LedgerEntries.ToListAsync());
    }
}
