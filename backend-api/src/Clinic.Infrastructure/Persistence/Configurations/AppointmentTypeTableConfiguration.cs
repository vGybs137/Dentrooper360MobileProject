using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class AppointmentTypeTableConfiguration : IEntityTypeConfiguration<AppointmentType>
{
    public void Configure(EntityTypeBuilder<AppointmentType> builder)
    {
        builder.ToTable("appointment_types");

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
        // Audit Fields
        // ============================================================
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(e => e.CreatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("created_by_provider_id");

        builder.Property(e => e.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Property(e => e.DeletedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("deleted_by_provider_id");

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(e => e.UpdatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("updated_by_provider_id");

        builder.Property(e => e.LastSyncedAt)
            .HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt)
            .HasColumnName("last_modified_at");

        // ============================================================
        // Indexes
        // ============================================================
        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_appointment_types_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================
        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.AppointmentTypeCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_appointment_types_created_by_provider");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.AppointmentTypeUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_appointment_types_updated_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.AppointmentTypeDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_appointment_types_deleted_by_provider");
    }
}
