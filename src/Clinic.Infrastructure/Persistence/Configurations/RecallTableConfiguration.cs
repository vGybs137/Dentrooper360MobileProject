using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class RecallTableConfiguration : IEntityTypeConfiguration<Recall>
{
    public void Configure(EntityTypeBuilder<Recall> builder)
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

        builder.Property(e => e.PatientId).HasColumnName("patient_id");

        builder.Property(e => e.AppointmentId).HasColumnName("appointment_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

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

        builder.ToTable("recalls");


        builder.Property(e => e.Date).HasColumnName("date");

        builder.Property(e => e.DueDate).HasColumnName("due_date");

        builder.Property(e => e.Interval).HasColumnName("interval");

        builder.Property(e => e.IsActive)
            .HasDefaultValue(true).HasAnnotation("Relational:DefaultConstraintName", "DF_recalls_is_active")
            .HasColumnName("is_active");

        builder.Property(e => e.Note).HasColumnName("note");

        builder.Property(e => e.ReminderInterval).HasColumnName("reminder_interval");

        builder.Property(e => e.ServiceCode)
            .HasMaxLength(50)
            .IsUnicode(false)
            .HasColumnName("service_code");

        builder.Property(e => e.ServiceNameAr)
            .HasMaxLength(255)
            .HasColumnName("service_name_ar");

        builder.Property(e => e.ServiceNameEn)
            .HasMaxLength(255)
            .HasColumnName("service_name_en");

        builder.Property(e => e.ServiceNameFr)
            .HasMaxLength(255)
            .HasColumnName("service_name_fr");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_recalls_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.RecallCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_recalls_created_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.RecallDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_recalls_deleted_by_provider");

        builder.HasOne(d => d.Patient).WithMany(p => p.Recalls)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_recalls_patient");

        builder.HasOne(d => d.Appointment).WithMany(p => p.Recalls)
            .HasForeignKey(d => d.AppointmentId)
            .HasConstraintName("FK_recalls_appointment");

        builder.HasOne(d => d.Provider).WithMany(p => p.RecallProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_recalls_provider");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.RecallUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_recalls_updated_by_provider");
    }
}
