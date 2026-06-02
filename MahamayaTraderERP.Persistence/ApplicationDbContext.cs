using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Persistence;

/// <summary>
/// The Entity Framework Core database context for the application. It includes the
/// ASP.NET Identity schema, exposes the aggregate roots as <see cref="DbSet{TEntity}"/>
/// properties, applies the entity configurations defined in this assembly, and
/// maintains audit metadata and soft-delete state on <see cref="AuditableEntity"/>.
/// </summary>
public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IApplicationDbContext
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IDeviceIdProvider _deviceIdProvider;

    /// <summary>Initializes a new instance of the <see cref="ApplicationDbContext"/> class.</summary>
    /// <param name="options">The options used to configure the context.</param>
    /// <param name="currentUserService">Supplies the identifier used to stamp audit fields.</param>
    /// <param name="deviceIdProvider">Supplies the device identifier used to stamp changes.</param>
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService currentUserService,
        IDeviceIdProvider deviceIdProvider)
        : base(options)
    {
        _currentUserService = currentUserService;
        _deviceIdProvider = deviceIdProvider;
    }

    /// <summary>Gets the set of products.</summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>Gets the set of product categories.</summary>
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();

    /// <summary>Gets the set of brands.</summary>
    public DbSet<Brand> Brands => Set<Brand>();

    /// <summary>Gets the set of suppliers.</summary>
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    /// <summary>Gets the set of customers.</summary>
    public DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Gets the inventory movement ledger.</summary>
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();

    /// <summary>Gets the set of purchase orders.</summary>
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    /// <summary>Gets the set of purchase order lines.</summary>
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();

    /// <summary>Gets the set of sales orders.</summary>
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    /// <summary>Gets the set of sales order lines.</summary>
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();

    /// <summary>Gets the set of returns (customer and supplier).</summary>
    public DbSet<ReturnOrder> Returns => Set<ReturnOrder>();

    /// <summary>Gets the set of return lines.</summary>
    public DbSet<ReturnLine> ReturnLines => Set<ReturnLine>();

    /// <summary>Gets the customer/supplier ledger entries.</summary>
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    /// <summary>Gets the set of recorded payments.</summary>
    public DbSet<Payment> Payments => Set<Payment>();

    /// <summary>Gets the set of issued refresh tokens.</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// When <c>true</c>, automatic audit/version stamping is skipped so that values
    /// received from synchronization are persisted verbatim.
    /// </summary>
    public bool SuppressAuditStamping { get; set; }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Treat the synchronization version as the optimistic-concurrency token on
        // every auditable entity.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(AuditableEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(AuditableEntity.Version))
                    .IsConcurrencyToken();
            }
        }
    }

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditingAndSoftDelete();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override int SaveChanges()
    {
        ApplyAuditingAndSoftDelete();
        return base.SaveChanges();
    }

    /// <summary>
    /// Stamps audit metadata on added and modified <see cref="AuditableEntity"/>
    /// instances, and converts hard deletes into soft deletes.
    /// </summary>
    private void ApplyAuditingAndSoftDelete()
    {
        if (SuppressAuditStamping)
        {
            return;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        string? userId = _currentUserService.UserId;
        string deviceId = _deviceIdProvider.DeviceId;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = userId;
                    entry.Entity.DeviceId = deviceId;
                    entry.Entity.Version = 1;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;
                    entry.Entity.DeviceId = deviceId;
                    entry.Entity.Version++;
                    break;

                case EntityState.Deleted:
                    // Soft delete: keep the row, flag it, and record who/when.
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;
                    entry.Entity.DeviceId = deviceId;
                    entry.Entity.Version++;
                    break;
            }
        }
    }
}
