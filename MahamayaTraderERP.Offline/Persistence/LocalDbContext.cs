using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Offline.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MahamayaTraderERP.Offline.Persistence;

/// <summary>
/// The on-device SQLite database. It stores the same domain entities as the cloud
/// database and implements <see cref="IApplicationDbContext"/> so the existing
/// CQRS handlers run unchanged offline. Every local change to a syncable entity is
/// captured into the <see cref="Outbox"/> for later upload.
/// </summary>
public class LocalDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IDeviceIdProvider _deviceIdProvider;

    /// <summary>Initializes a new instance of the <see cref="LocalDbContext"/> class.</summary>
    public LocalDbContext(
        DbContextOptions<LocalDbContext> options,
        ICurrentUserService currentUserService,
        IDeviceIdProvider deviceIdProvider)
        : base(options)
    {
        _currentUserService = currentUserService;
        _deviceIdProvider = deviceIdProvider;
    }

    /// <summary>
    /// When <c>true</c>, change capture into the outbox is suppressed. Set while
    /// applying changes pulled from the server so they are not echoed back.
    /// </summary>
    public bool SuppressOutbox { get; set; }

    /// <summary>
    /// When <c>true</c>, automatic audit/version stamping is skipped so that values
    /// received from synchronization are persisted verbatim.
    /// </summary>
    public bool SuppressAuditStamping { get; set; }

    /// <inheritdoc />
    public DbSet<Product> Products => Set<Product>();

    /// <inheritdoc />
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();

    /// <inheritdoc />
    public DbSet<Brand> Brands => Set<Brand>();

    /// <inheritdoc />
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    /// <inheritdoc />
    public DbSet<Customer> Customers => Set<Customer>();

    /// <inheritdoc />
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();

    /// <inheritdoc />
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    /// <inheritdoc />
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();

    /// <inheritdoc />
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    /// <inheritdoc />
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();

    /// <inheritdoc />
    public DbSet<ReturnOrder> Returns => Set<ReturnOrder>();

    /// <inheritdoc />
    public DbSet<ReturnLine> ReturnLines => Set<ReturnLine>();

    /// <inheritdoc />
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    /// <inheritdoc />
    public DbSet<Payment> Payments => Set<Payment>();

    /// <summary>Gets the queue of locally-made changes awaiting upload.</summary>
    public DbSet<OutboxEntry> Outbox => Set<OutboxEntry>();

    /// <summary>Gets the singleton pull checkpoint.</summary>
    public DbSet<SyncCheckpoint> Checkpoints => Set<SyncCheckpoint>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProductCategory>(b =>
        {
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).IsRequired().HasMaxLength(100);
            b.HasIndex(c => c.Name).IsUnique();
            b.HasQueryFilter(c => !c.IsDeleted);
        });

        modelBuilder.Entity<Brand>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
            b.HasIndex(x => x.Name).IsUnique();
            b.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<Product>(b =>
        {
            b.HasKey(p => p.Id);
            b.Property(p => p.Name).IsRequired().HasMaxLength(200);
            b.Property(p => p.Sku).IsRequired().HasMaxLength(50);
            b.Property(p => p.UnitOfMeasure).IsRequired().HasMaxLength(20);
            b.Property(p => p.UnitPrice).HasPrecision(18, 2);
            b.Property(p => p.CostPrice).HasPrecision(18, 2);
            b.HasIndex(p => p.Sku).IsUnique();
            b.HasOne(p => p.ProductCategory).WithMany(c => c.Products)
                .HasForeignKey(p => p.ProductCategoryId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(p => p.Brand).WithMany(br => br.Products)
                .HasForeignKey(p => p.BrandId).OnDelete(DeleteBehavior.SetNull);
            b.HasQueryFilter(p => !p.IsDeleted);
        });

        modelBuilder.Entity<Supplier>().HasQueryFilter(s => !s.IsDeleted);
        modelBuilder.Entity<Customer>().HasQueryFilter(c => !c.IsDeleted);
        modelBuilder.Entity<InventoryTransaction>().HasQueryFilter(t => !t.IsDeleted);
        modelBuilder.Entity<PurchaseOrder>().HasQueryFilter(o => !o.IsDeleted);
        modelBuilder.Entity<PurchaseOrderLine>().HasQueryFilter(l => !l.IsDeleted);
        modelBuilder.Entity<SalesOrder>().HasQueryFilter(o => !o.IsDeleted);
        modelBuilder.Entity<SalesOrderLine>().HasQueryFilter(l => !l.IsDeleted);
        modelBuilder.Entity<ReturnOrder>().HasQueryFilter(r => !r.IsDeleted);
        modelBuilder.Entity<ReturnLine>().HasQueryFilter(l => !l.IsDeleted);
        modelBuilder.Entity<LedgerEntry>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Payment>().HasQueryFilter(p => !p.IsDeleted);

        // Version is the optimistic-concurrency token on every auditable entity.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(AuditableEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(AuditableEntity.Version))
                    .IsConcurrencyToken();
            }
        }

        // SQLite cannot compare/order DateTimeOffset; store them as sortable UTC ticks.
        var dto = new ValueConverter<DateTimeOffset, long>(
            v => v.UtcTicks,
            v => new DateTimeOffset(v, TimeSpan.Zero));
        var nullableDto = new ValueConverter<DateTimeOffset?, long?>(
            v => v.HasValue ? v.Value.UtcTicks : null,
            v => v.HasValue ? new DateTimeOffset(v.Value, TimeSpan.Zero) : null);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTimeOffset))
                {
                    property.SetValueConverter(dto);
                }
                else if (property.ClrType == typeof(DateTimeOffset?))
                {
                    property.SetValueConverter(nullableDto);
                }
            }
        }

        modelBuilder.Entity<OutboxEntry>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.EntityType).IsRequired().HasMaxLength(100);
            b.HasIndex(e => e.State);
        });

        modelBuilder.Entity<SyncCheckpoint>().HasKey(c => c.Id);
    }

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        // When applying server changes we keep the server's audit/version values
        // verbatim and do not enqueue them back into the outbox.
        if (!SuppressOutbox && !SuppressAuditStamping)
        {
            ApplyAuditing(now);
            CaptureOutbox(now);
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditing(DateTimeOffset now)
    {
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
                    entry.Entity.Version = entry.Entity.Version == 0 ? 1 : entry.Entity.Version;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;
                    entry.Entity.DeviceId = deviceId;
                    entry.Entity.Version++;
                    break;

                case EntityState.Deleted:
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

    private void CaptureOutbox(DateTimeOffset now)
    {
        var captured = new List<OutboxEntry>();

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (!SyncableTypes.IsSyncable(entry.Entity.GetType()) || entry.State != EntityState.Modified
                && entry.State != EntityState.Added)
            {
                continue;
            }

            SyncOperation operation = entry.Entity.IsDeleted
                ? SyncOperation.Delete
                : entry.State == EntityState.Added ? SyncOperation.Create : SyncOperation.Update;

            var values = new Dictionary<string, object?>();
            foreach (var property in entry.CurrentValues.Properties)
            {
                values[property.Name] = entry.CurrentValues[property.Name];
            }

            captured.Add(new OutboxEntry
            {
                EntityType = entry.Entity.GetType().Name,
                EntityId = entry.Entity.Id,
                Operation = operation,
                PayloadJson = SyncJson.Serialize(values),
                Version = entry.Entity.Version,
                DeviceId = entry.Entity.DeviceId ?? _deviceIdProvider.DeviceId,
                CreatedAt = now
            });
        }

        if (captured.Count > 0)
        {
            Outbox.AddRange(captured);
        }
    }
}
