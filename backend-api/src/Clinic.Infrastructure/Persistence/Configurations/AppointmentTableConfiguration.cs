using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class AppointmentTableConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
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

        builder.Property(e => e.LocationId)
            .HasMaxLength(450)
            .HasColumnName("location_id");

        builder.Property(e => e.PatientId).HasColumnName("patient_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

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

        builder.ToTable("appointments");

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.Description)
            .HasMaxLength(150)
            .HasColumnName("description");

        builder.Property(e => e.EndTime).HasColumnName("end_time");

        builder.Property(e => e.StartTime).HasColumnName("start_time");

        builder.Property(e => e.Status)
            .HasMaxLength(50)
            .IsUnicode(false)
            .HasDefaultValue("New")
            .HasColumnName("status");

        builder.Property(e => e.Subject)
            .HasMaxLength(250)
            .HasColumnName("subject");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_appointments_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.AppointmentCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .HasConstraintName("FK_appointments_created_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.AppointmentDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_appointments_deleted_by_provider");

        builder.HasOne(d => d.Location).WithMany(p => p.Appointments)
            .HasForeignKey(d => d.LocationId)
            .HasConstraintName("FK_appointments_location");

        builder.HasOne(d => d.Patient).WithMany(p => p.Appointments)
            .HasForeignKey(d => d.PatientId)
            .HasConstraintName("FK_appointments_patient");

        builder.HasOne(d => d.Provider).WithMany(p => p.AppointmentProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_appointments_provider");

        builder.HasOne(d => d.Type).WithMany(p => p.Appointments)
            .HasForeignKey(d => d.TypeId)
            .HasConstraintName("FK_appointments_type");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.AppointmentUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_appointments_updated_by_provider");
    }
}
