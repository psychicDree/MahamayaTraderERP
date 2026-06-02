using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MahamayaTraderERP.Persistence.Configurations;

/// <summary>Entity Framework Core configuration for <see cref="Brand"/>.</summary>
public class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.Description)
            .HasMaxLength(500);

        builder.Property(b => b.IsActive)
            .IsRequired();

        builder.Property(b => b.CreatedBy)
            .HasMaxLength(450);

        builder.Property(b => b.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(b => b.Name)
            .IsUnique();

        // Exclude soft-deleted brands from all queries by default.
        builder.HasQueryFilter(b => !b.IsDeleted);
    }
}
