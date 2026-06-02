using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MahamayaTraderERP.Persistence.Configurations;

/// <summary>Entity Framework Core configuration for <see cref="LedgerEntry"/>.</summary>
public class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.PartyType).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.EntryType).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.Reference).HasMaxLength(100);
        builder.Property(e => e.Notes).HasMaxLength(500);
        builder.Property(e => e.CreatedBy).HasMaxLength(450);
        builder.Property(e => e.UpdatedBy).HasMaxLength(450);

        builder.HasIndex(e => new { e.PartyType, e.PartyId });

        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}

/// <summary>Entity Framework Core configuration for <see cref="Payment"/>.</summary>
public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PaymentNumber).IsRequired().HasMaxLength(50);
        builder.Property(p => p.PartyType).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.Reference).HasMaxLength(100);
        builder.Property(p => p.Notes).HasMaxLength(500);
        builder.Property(p => p.CreatedBy).HasMaxLength(450);
        builder.Property(p => p.UpdatedBy).HasMaxLength(450);

        builder.HasIndex(p => p.PaymentNumber).IsUnique();
        builder.HasIndex(p => new { p.PartyType, p.PartyId });

        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
