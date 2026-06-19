using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class AppointmentTableConfig : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");
        builder.Property(e => e.PatientId)
            .HasColumnName("patient_id");
        builder.Property(e => e.TypeId)
            .HasColumnName("type_id");
        builder.Property(e => e.LocationId)
            .HasColumnName("location_id");

        builder.Property(e => e.Subject)
            .IsRequired()
            .HasMaxLength(250)
            .HasColumnName("subject");
        builder.Property(e => e.Status)
            .HasMaxLength(50)
            .HasColumnName("status");
        builder.Property(e => e.Description)
            .HasMaxLength(150)
            .HasColumnName("description");

        builder.Property(e => e.EndTime)
            .HasColumnName("end_time");
        builder.Property(e => e.StartTime)
            .HasColumnName("start_time");

        builder.Property(e => e.IsVisible)
            .HasColumnName("is_visible");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => e.PatientId, "IX_appointments_patient_id");
        builder.HasIndex(e => e.ProviderId, "IX_appointments_provider_id");
        builder.HasIndex(e => e.TypeId, "IX_appointments_type_id");
        builder.HasIndex(e => e.LocationId, "IX_appointments_location_id");

        builder.HasIndex(e => new { e.CustomerId, e.ProviderId, e.LocationId }, "IX_appointments_customer_id_provider_id_location_id");
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId, e.StartTime }, "IX_appointments_customer_id_provider_id_start_time");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.CreatedByProvider)
            .WithMany(p => p.AppointmentCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId);

        builder.HasOne(d => d.Location)
            .WithMany(p => p.Appointments)
            .HasForeignKey(d => d.LocationId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.ModifiedByProvider)
            .WithMany(p => p.AppointmentModifiedByProviders)
            .HasForeignKey(d => d.ModifiedByProviderId);

        builder.HasOne(d => d.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(d => d.Provider)
            .WithMany(p => p.AppointmentProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Type)
            .WithMany(p => p.Appointments)
            .HasForeignKey(d => d.TypeId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}