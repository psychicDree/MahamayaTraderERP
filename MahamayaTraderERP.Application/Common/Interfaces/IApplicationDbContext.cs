using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace MahamayaTraderERP.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the EF Core context exposed to the application layer so that
/// CQRS handlers can query and persist domain data without depending on the
/// persistence project directly.
/// </summary>
public interface IApplicationDbContext
{
    /// <summary>Gets the set of products.</summary>
    DbSet<Product> Products { get; }

    /// <summary>Gets the set of product categories.</summary>
    DbSet<ProductCategory> ProductCategories { get; }

    /// <summary>Gets the set of brands.</summary>
    DbSet<Brand> Brands { get; }

    /// <summary>Gets the set of suppliers.</summary>
    DbSet<Supplier> Suppliers { get; }

    /// <summary>Gets the set of customers.</summary>
    DbSet<Customer> Customers { get; }

    /// <summary>Gets the inventory movement ledger.</summary>
    DbSet<InventoryTransaction> InventoryTransactions { get; }

    /// <summary>Gets the set of purchase orders.</summary>
    DbSet<PurchaseOrder> PurchaseOrders { get; }

    /// <summary>Gets the set of purchase order lines.</summary>
    DbSet<PurchaseOrderLine> PurchaseOrderLines { get; }

    /// <summary>Gets the set of sales orders.</summary>
    DbSet<SalesOrder> SalesOrders { get; }

    /// <summary>Gets the set of sales order lines.</summary>
    DbSet<SalesOrderLine> SalesOrderLines { get; }

    /// <summary>Gets the set of returns (customer and supplier).</summary>
    DbSet<ReturnOrder> Returns { get; }

    /// <summary>Gets the set of return lines.</summary>
    DbSet<ReturnLine> ReturnLines { get; }

    /// <summary>Gets the customer/supplier ledger entries.</summary>
    DbSet<LedgerEntry> LedgerEntries { get; }

    /// <summary>Gets the set of recorded payments.</summary>
    DbSet<Payment> Payments { get; }

    /// <summary>
    /// Gets or sets a value indicating whether automatic audit/version stamping is
    /// suppressed for the next save. Set while applying changes received from
    /// synchronization so the originating audit and version values are preserved.
    /// </summary>
    bool SuppressAuditStamping { get; set; }

    /// <summary>Gets the change-tracking entry for the given entity.</summary>
    EntityEntry Entry(object entity);

    /// <summary>Persists pending changes to the database.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
