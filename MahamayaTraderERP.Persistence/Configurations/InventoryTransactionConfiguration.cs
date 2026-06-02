using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MahamayaTraderERP.Persistence.Configurations;

/// <summary>Entity Framework Core configuration for <see cref="InventoryTransaction"/>.</summary>
public class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.UnitCost).HasPrecision(18, 2);
        builder.Property(t => t.Reference).HasMaxLength(100);
        builder.Property(t => t.Notes).HasMaxLength(500);
        builder.Property(t => t.CreatedBy).HasMaxLength(450);
        builder.Property(t => t.UpdatedBy).HasMaxLength(450);

        builder.HasIndex(t => t.ProductId);

        builder.HasOne(t => t.Product)
            .WithMany()
            .HasForeignKey(t => t.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(t => !t.IsDeleted);
    }
}
