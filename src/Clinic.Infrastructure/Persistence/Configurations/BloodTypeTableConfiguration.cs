using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class BloodTypeTableConfiguration : IEntityTypeConfiguration<BloodType>
{
    public void Configure(EntityTypeBuilder<BloodType> builder)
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

        builder.ToTable("blood_types");


        builder.Property(e => e.Name)
            .HasMaxLength(6)
            .HasColumnName("name");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_blood_types_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");
    }
}
