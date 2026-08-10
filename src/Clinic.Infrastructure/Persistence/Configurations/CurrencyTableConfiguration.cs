using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class CurrencyTableConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        // ============================================================
        // Primary Key
        // ============================================================

        builder.HasKey(x => x.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        // ============================================================
        // Tenant Keys
        // ============================================================

        builder.Property(e => e.CoreId)
            .HasMaxLength(150)
            .HasColumnName("core_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        // ============================================================
        // Business Fields
        // ============================================================

        builder.ToTable("currencies");


        builder.Property(e => e.Decimals).HasColumnName("decimals");

        builder.Property(e => e.Symbol)
            .HasMaxLength(50)
            .HasColumnName("symbol");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_currencies_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");
    }
}
