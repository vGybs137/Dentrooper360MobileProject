using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class ServiceTableConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services");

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

        builder.Property(e => e.CustomerId)
            .HasColumnName("customer_id");

        // ============================================================
        // Foreign Keys
        // ============================================================
        builder.Property(e => e.PatientId)
            .HasColumnName("patient_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.StatusId)
            .HasMaxLength(450)
            .HasColumnName("status_id");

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
        // Business Fields
        // ============================================================


        builder.Property(e => e.Code)
            .HasMaxLength(50)
            .IsUnicode(false)
            .HasColumnName("code");

        builder.Property(e => e.Color)
            .HasColumnName("color");

        builder.Property(e => e.Date)
            .HasColumnName("date");

        builder.Property(e => e.Fee)
            .HasColumnName("fee");

        builder.Property(e => e.IsPosted)
            .HasColumnName("is_posted");

        builder.Property(e => e.NameAr)
            .HasMaxLength(255)
            .HasColumnName("name_ar");

        builder.Property(e => e.NameEn)
            .HasMaxLength(255)
            .HasColumnName("name_en");

        builder.Property(e => e.NameFr)
            .HasMaxLength(255)
            .HasColumnName("name_fr");

        builder.Property(e => e.Note).HasColumnName("note");

        builder.Property(e => e.PostedDate).HasColumnName("posted_date");

        // ============================================================
        // Indexes
        // ============================================================
        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_services_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================
        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.ServiceCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_services_created_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.ServiceDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_services_deleted_by_provider");

        builder.HasOne(d => d.Patient).WithMany(p => p.Services)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_services_patient");

        builder.HasOne(d => d.Provider).WithMany(p => p.ServiceProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_services_provider");

        builder.HasOne(d => d.Status).WithMany(p => p.Services)
            .HasForeignKey(d => d.StatusId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_services_status");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.ServiceUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_services_updated_by_provider");
    }
}
