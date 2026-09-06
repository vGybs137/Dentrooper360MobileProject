using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class PatientTableConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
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
        // Foreign Keys
        // ============================================================

        builder.Property(e => e.CurrencyId)
            .HasMaxLength(450)
            .HasColumnName("currency_id");

        builder.Property(e => e.PersonId).HasColumnName("person_id");

        // ============================================================
        // Audit Fields
        // ============================================================

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.CreatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("created_by_provider_id");

        builder.Property(e => e.DeletedAt).HasColumnName("deleted_at");

        builder.Property(e => e.DeletedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("deleted_by_provider_id");

        builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");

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

        builder.ToTable("patients");

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.Balance).HasColumnName("balance");

        builder.Property(e => e.IsVip).HasColumnName("is_vip");

        builder.Property(e => e.FileDate).HasColumnName("file_date");

        builder.Property(e => e.ReferralSource)
            .HasMaxLength(150)
            .HasColumnName("referral_source");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_patients_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.PatientCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_patients_created_by_provider");

        builder.HasOne(d => d.Currency).WithMany(p => p.Patients)
            .HasForeignKey(d => d.CurrencyId)
            .HasConstraintName("FK_patients_currency");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.PatientDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_patients_deleted_by_provider");

        builder.HasOne(d => d.Person).WithMany(p => p.Patients)
            .HasForeignKey(d => d.PersonId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_patients_person");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.PatientUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_patients_updated_by_provider");
    }
}
