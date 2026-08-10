using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class AppointmentTypeTableConfiguration : IEntityTypeConfiguration<AppointmentType>
{
    public void Configure(EntityTypeBuilder<AppointmentType> builder)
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

        builder.ToTable("appointment_types");


        builder.Property(e => e.Color).HasColumnName("color");

        builder.Property(e => e.NameAr)
            .HasMaxLength(50)
            .HasColumnName("name_ar");

        builder.Property(e => e.NameEn)
            .HasMaxLength(50)
            .HasColumnName("name_en");

        builder.Property(e => e.NameFr)
            .HasMaxLength(50)
            .HasColumnName("name_fr");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_appointment_types_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");
    }
}
