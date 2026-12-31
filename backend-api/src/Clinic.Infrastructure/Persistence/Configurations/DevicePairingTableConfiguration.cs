using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class DevicePairingTableConfiguration : IEntityTypeConfiguration<DevicePairing>
{
    public void Configure(EntityTypeBuilder<DevicePairing> builder)
    {
        builder.ToTable("device_pairings");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        // Non-null principal for operator-session tenant/device FKs. Unpaired rows keep
        // customer_id null; this stored value is the empty GUID and cannot match a session.
        // A computed column cannot be an EF key because pairing updates customer_id.
        builder.Property<Guid>("PrincipalCustomerId")
            .HasColumnName("principal_customer_id");

        builder.Property(e => e.ProductId)
            .HasMaxLength(100)
            .HasColumnName("product_id");

        builder.Property(e => e.DeviceId).HasColumnName("device_id");

        builder.Property(e => e.DeviceName)
            .HasMaxLength(100)
            .HasColumnName("device_name");

        builder.Property(e => e.Platform)
            .HasMaxLength(50)
            .HasColumnName("platform");

        builder.Property(e => e.Version)
            .HasMaxLength(50)
            .HasColumnName("version");

        builder.Property(e => e.ApiKeyHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("api_key_hash");

        builder.Property(e => e.RegistrationKeyHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("registration_key_hash");

        builder.Property(e => e.PairedAt).HasColumnName("paired_at");

        builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");

        builder.Property(e => e.FailedAttempts).HasColumnName("failed_attempts");

        builder.Property(e => e.IsLocked).HasColumnName("is_locked");

        builder.Property(e => e.LockedUntil).HasColumnName("locked_until");

        builder.Property(e => e.ConcurrencyVersion)
            .HasDefaultValue(1L)
            .IsConcurrencyToken()
            .HasColumnName("concurrency_version");

        builder.HasIndex(e => new { e.DeviceId, e.CustomerId }, "UX_device_pairings_device_id_customer_id")
            .IsUnique()
            .HasFilter("[customer_id] IS NOT NULL");

        builder.HasIndex(e => e.DeviceId, "UX_device_pairings_device_id_unpaired")
            .IsUnique()
            .HasFilter("[customer_id] IS NULL");

        builder.HasIndex(e => new { e.ApiKeyHash, e.CustomerId }, "UX_device_pairings_api_key_hash_customer_id")
            .IsUnique()
            .HasFilter("[customer_id] IS NOT NULL");

        builder.HasIndex(e => e.RegistrationKeyHash, "IX_device_pairings_registration_key_hash");

        builder.HasIndex(e => e.CustomerId, "IX_device_pairings_customer_id");

        builder.HasAlternateKey("Id", "PrincipalCustomerId", "DeviceId")
            .HasName("AK_device_pairings_id_principal_customer_id_device_id");
    }
}
