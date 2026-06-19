using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ServiceTableConfig : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services");

        builder.MapAuditableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.PatientId)
            .HasColumnName("patient_id");
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");
        builder.Property(e => e.StatusId)
            .HasColumnName("status_id");

        builder.Property(e => e.Code)
            .HasMaxLength(50)
            .HasColumnName("code");
        builder.Property(e => e.NameEn)
            .HasMaxLength(250)
            .HasColumnName("name_en");
        builder.Property(e => e.NameAr)
            .HasMaxLength(250)
            .HasColumnName("name_ar");
        builder.Property(e => e.NameFr)
            .HasMaxLength(250)
            .HasColumnName("name_fr");

        builder.Property(e => e.Fee)
            .HasColumnName("fee");

        builder.Property(e => e.IsPosted)
            .HasColumnName("is_posted");
        builder.Property(e => e.PostedDate)
            .HasColumnName("posted_date");
        builder.Property(e => e.Date)
            .HasColumnName("date");

        // ----------------------
        // Business columns
        // ----------------------
        builder.HasIndex(e => e.CreatedByProviderId, "IX_services_created_by_provider_id");
        builder.HasIndex(e => e.ModifiedByProviderId, "IX_services_modified_by_provider_id");
        builder.HasIndex(e => e.PatientId, "IX_services_patient_id");
        builder.HasIndex(e => e.ProviderId, "IX_services_provider_id");
        builder.HasIndex(e => e.StatusId, "IX_services_status_id");

        builder.HasIndex(e => new { e.CustomerId, e.PatientId }, "IX_services_customer_id_patient_id");
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId, e.Date }, "IX_services_customer_id_provider_id_date");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.CreatedByProvider)
            .WithMany(p => p.ServiceCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId);

        builder.HasOne(d => d.ModifiedByProvider)
            .WithMany(p => p.ServiceModifiedByProviders)
            .HasForeignKey(d => d.ModifiedByProviderId);

        builder.HasOne(d => d.Patient)
            .WithMany(p => p.Services)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Provider)
            .WithMany(p => p.ServiceProviders)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Status)
            .WithMany(p => p.Services)
            .HasForeignKey(d => d.StatusId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}