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
