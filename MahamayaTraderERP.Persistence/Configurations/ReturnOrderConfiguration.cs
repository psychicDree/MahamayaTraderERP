using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MahamayaTraderERP.Persistence.Configurations;

/// <summary>Entity Framework Core configuration for <see cref="ReturnOrder"/>.</summary>
public class ReturnOrderConfiguration : IEntityTypeConfiguration<ReturnOrder>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ReturnOrder> builder)
    {
        builder.ToTable("Returns");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ReturnNumber).IsRequired().HasMaxLength(50);
        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.TotalAmount).HasPrecision(18, 2);
        builder.Property(r => r.Reason).HasMaxLength(500);
        builder.Property(r => r.CreatedBy).HasMaxLength(450);
        builder.Property(r => r.UpdatedBy).HasMaxLength(450);

        builder.HasIndex(r => r.ReturnNumber).IsUnique();

        builder.HasOne(r => r.Customer)
            .WithMany()
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Supplier)
            .WithMany()
            .HasForeignKey(r => r.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(r => r.Lines)
            .WithOne(l => l.ReturnOrder)
            .HasForeignKey(l => l.ReturnOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(r => !r.IsDeleted);
    }
}

/// <summary>Entity Framework Core configuration for <see cref="ReturnLine"/>.</summary>
public class ReturnLineConfiguration : IEntityTypeConfiguration<ReturnLine>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ReturnLine> builder)
    {
        builder.ToTable("ReturnLines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.UnitPrice).HasPrecision(18, 2);
        builder.Property(l => l.LineTotal).HasPrecision(18, 2);
        builder.Property(l => l.Condition).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.CreatedBy).HasMaxLength(450);
        builder.Property(l => l.UpdatedBy).HasMaxLength(450);

        builder.HasOne(l => l.Product)
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(l => !l.IsDeleted);
    }
}
