using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class DeviceSessionTableConfiguration : IEntityTypeConfiguration<DeviceSession>
{
    public void Configure(EntityTypeBuilder<DeviceSession> builder)
    {
        builder.ToTable(
            "device_sessions",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_device_sessions_product_id_not_empty",
                    "[product_id] <> ''");
                table.HasCheckConstraint(
                    "CK_device_sessions_expires_at",
                    "[expires_at] >= [created_at]");
            });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.DevicePairingId).HasColumnName("device_pairing_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProductId)
            .HasMaxLength(100)
            .HasColumnName("product_id");

        builder.Property(e => e.DeviceId).HasColumnName("device_id");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.LastActivityAt).HasColumnName("last_activity_at");

        builder.Property(e => e.ExpiresAt).HasColumnName("expires_at");

        builder.Property(e => e.RevokedAt).HasColumnName("revoked_at");

        builder.Property(e => e.RevocationReason)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("revocation_reason");

        builder.Property(e => e.ConcurrencyVersion)
            .HasDefaultValue(1L)
            .IsConcurrencyToken()
            .HasColumnName("concurrency_version");

        builder.HasIndex(
            e => new { e.DevicePairingId, e.RevokedAt },
            "IX_device_sessions_device_pairing_id_revoked_at");

        builder.HasIndex(
            e => new { e.DeviceId, e.CustomerId, e.RevokedAt },
            "IX_device_sessions_device_customer_revoked_at");

        builder.HasIndex(e => e.ExpiresAt, "IX_device_sessions_expires_at");

        builder.HasOne(e => e.DevicePairing)
            .WithMany(pairing => pairing.DeviceSessions)
            .HasForeignKey(e => e.DevicePairingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_device_sessions_device_pairings");
    }
}
