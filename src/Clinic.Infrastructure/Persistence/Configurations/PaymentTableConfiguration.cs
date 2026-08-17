using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class PaymentTableConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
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

        builder.Property(e => e.MethodId)
            .HasMaxLength(450)
            .HasColumnName("method_id");

        builder.Property(e => e.PatientId).HasColumnName("patient_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.StatusId)
            .HasMaxLength(450)
            .HasColumnName("status_id");

        builder.Property(e => e.TypeId)
            .HasMaxLength(450)
            .HasColumnName("type_id");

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

        builder.ToTable("payments");


        builder.Property(e => e.Amount).HasColumnName("amount");

        builder.Property(e => e.Date).HasColumnName("date");

        builder.Property(e => e.Description).HasColumnName("description");

        builder.Property(e => e.IsActive)
            .HasDefaultValue(true, "DF_payments_is_active")
            .HasColumnName("is_active");

        builder.Property(e => e.IsPosted).HasColumnName("is_posted");

        builder.Property(e => e.PostedDate).HasColumnName("posted_date");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_payments_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.PaymentCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_created_by_provider");

        builder.HasOne(d => d.Currency).WithMany(p => p.Payments)
            .HasForeignKey(d => d.CurrencyId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_currency");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.PaymentDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_payments_deleted_by_provider");

        builder.HasOne(d => d.Method).WithMany(p => p.Payments)
            .HasForeignKey(d => d.MethodId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_method");

        builder.HasOne(d => d.Patient).WithMany(p => p.Payments)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_patient");

        builder.HasOne(d => d.Provider).WithMany(p => p.PaymentProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_provider");

        builder.HasOne(d => d.Status).WithMany(p => p.Payments)
            .HasForeignKey(d => d.StatusId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_status");

        builder.HasOne(d => d.Type).WithMany(p => p.Payments)
            .HasForeignKey(d => d.TypeId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_payments_type");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.PaymentUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_payments_updated_by_provider");
    }
}
