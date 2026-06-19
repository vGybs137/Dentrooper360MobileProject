using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;
using Clinic.Infrastructure.Persistence.Extensions;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ProviderLocationTableConfig : IEntityTypeConfiguration<ProviderLocation>
{
    public void Configure(EntityTypeBuilder<ProviderLocation> builder)
    {
        builder.ToTable("provider_locations");

        builder.MapSyncableEntity();

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.LocationId)
            .HasColumnName("location_id");
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");

        builder.Property(e => e.ClinicName)
            .HasMaxLength(50)
            .HasColumnName("clinic_name");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "IX_provider_locations_customer_id_provider_id");
        builder.HasIndex(e => e.LocationId, "IX_provider_locations_location_id");
        builder.HasIndex(e => new { e.ProviderId, e.LocationId }, "IX_provider_locations_provider_id_location_id")
            .IsUnique();

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.Location)
            .WithMany(p => p.ProviderLocations)
            .HasForeignKey(d => d.LocationId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(d => d.Provider)
            .WithMany(p => p.ProviderLocations)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}