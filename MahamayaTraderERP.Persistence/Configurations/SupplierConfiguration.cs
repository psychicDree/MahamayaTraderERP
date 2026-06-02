using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MahamayaTraderERP.Persistence.Configurations;

/// <summary>Entity Framework Core configuration for <see cref="Supplier"/>.</summary>
public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.ContactPerson).HasMaxLength(150);
        builder.Property(s => s.Email).HasMaxLength(256);
        builder.Property(s => s.Phone).HasMaxLength(40);
        builder.Property(s => s.Address).HasMaxLength(500);
        builder.Property(s => s.TaxNumber).HasMaxLength(50);
        builder.Property(s => s.OpeningBalance).HasPrecision(18, 2);
        builder.Property(s => s.CreatedBy).HasMaxLength(450);
        builder.Property(s => s.UpdatedBy).HasMaxLength(450);

        builder.HasIndex(s => s.Name);

        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}
