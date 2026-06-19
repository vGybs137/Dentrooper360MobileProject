using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class DevicePairingTableConfig : IEntityTypeConfiguration<DevicePairing>
{
    public void Configure(EntityTypeBuilder<DevicePairing> builder)
    {
        builder.ToTable("device_pairings");

        // ----------------------
        // Unique identifier
        // ----------------------
        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        // ----------------------
        // Business columns
        // ----------------------
        builder.Property(e => e.CustomerId)
            .HasMaxLength(200)
            .HasColumnName("customer_id");
        builder.Property(e => e.DeviceId)
            .HasMaxLength(128)
            .HasColumnName("device_id");

        builder.Property(e => e.Platform)
            .HasMaxLength(32)
            .HasColumnName("platform");
        builder.Property(e => e.RegistrationKeyHash)
            .HasMaxLength(64)
            .HasColumnName("registration_key_hash");
        builder.Property(e => e.Version)
            .HasMaxLength(32)
            .HasColumnName("version");

        // ----------------------
        // Audit columns
        // ----------------------
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at");
        builder.Property(e => e.ModifiedAt)
            .HasColumnName("modified_at");
        builder.Property(e => e.LastPairedAtUtc)
            .HasColumnName("last_paired_at_utc");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => new { e.CustomerId, e.DeviceId }, "IX_device_pairings_customer_id_device_id")
            .IsUnique();
    }
}