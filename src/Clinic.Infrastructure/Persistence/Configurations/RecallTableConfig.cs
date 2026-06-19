using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class RecallTableConfig : IEntityTypeConfiguration<Recall>
{
    public void Configure(EntityTypeBuilder<Recall> builder)
    {
        builder.ToTable("recalls");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.PatientId)
            .HasColumnName("patient_id");
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");

        builder.Property(e => e.ServiceCode)
            .HasMaxLength(50)
            .HasColumnName("service_code");
        builder.Property(e => e.ServiceNameEn)
            .HasMaxLength(250)
            .HasColumnName("service_name_en");
        builder.Property(e => e.ServiceNameAr)
            .HasMaxLength(250)
            .HasColumnName("service_name_ar");
        builder.Property(e => e.ServiceNameFr)
            .HasMaxLength(250)
            .HasColumnName("service_name_fr");

        builder.Property(e => e.Interval)
            .HasColumnName("interval");
        builder.Property(e => e.ReminderInterval)
            .HasColumnName("reminder_interval");
        builder.Property(e => e.Date)
            .HasColumnName("date");
        builder.Property(e => e.DueDate)
            .HasColumnName("due_date");

        builder.Property(e => e.Note)
            .HasMaxLength(500)
            .HasColumnName("note");

        builder.Property(e => e.IsActive)
            .HasColumnName("is_active");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => e.CreatedByProviderId, "IX_recalls_created_by_provider_id");
        builder.HasIndex(e => e.ModifiedByProviderId, "IX_recalls_modified_by_provider_id");
        builder.HasIndex(e => e.PatientId, "IX_recalls_patient_id");
        builder.HasIndex(e => e.ProviderId, "IX_recalls_provider_id");

        builder.HasIndex(e => new { e.CustomerId, e.PatientId }, "IX_recalls_customer_id_patient_id");
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "IX_recalls_customer_id_provider_id");
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId, e.DueDate }, "IX_recalls_customer_id_provider_id_due_date");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.CreatedByProvider)
            .WithMany(p => p.RecallCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId);

        builder.HasOne(d => d.ModifiedByProvider)
            .WithMany(p => p.RecallModifiedByProviders)
            .HasForeignKey(d => d.ModifiedByProviderId);

        builder.HasOne(d => d.Patient)
            .WithMany(p => p.Recalls)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Provider)
            .WithMany(p => p.RecallProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}