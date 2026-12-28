using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class RegistrationRecoveryCredentialTableConfiguration
    : IEntityTypeConfiguration<RegistrationRecoveryCredential>
{
    public void Configure(EntityTypeBuilder<RegistrationRecoveryCredential> builder)
    {
        builder.ToTable(
            "registration_recovery_credentials",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_registration_recovery_credentials_hash_not_empty",
                    "[credential_hash] <> ''");
                table.HasCheckConstraint(
                    "CK_registration_recovery_credentials_expires_at",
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

        builder.Property(e => e.FamilyId).HasColumnName("family_id");

        builder.Property(e => e.CredentialHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("credential_hash");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.LastUsedAt).HasColumnName("last_used_at");

        builder.Property(e => e.ExpiresAt).HasColumnName("expires_at");

        builder.Property(e => e.ConsumedAt).HasColumnName("consumed_at");

        builder.Property(e => e.RevokedAt).HasColumnName("revoked_at");

        builder.Property(e => e.RevocationReason)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("revocation_reason");

        builder.Property(e => e.ReplacedByCredentialId).HasColumnName("replaced_by_credential_id");

        builder.Property(e => e.ConcurrencyVersion)
            .HasDefaultValue(1L)
            .IsConcurrencyToken()
            .HasColumnName("concurrency_version");

        builder.HasIndex(
            e => e.CredentialHash,
            "UX_registration_recovery_credentials_credential_hash")
            .IsUnique();

        builder.HasIndex(
            e => e.DevicePairingId,
            "UX_registration_recovery_credentials_active_registration")
            .IsUnique()
            .HasFilter("[revoked_at] IS NULL");

        builder.HasIndex(
            e => new { e.FamilyId, e.RevokedAt },
            "IX_registration_recovery_credentials_family_id_revoked_at");

        builder.HasIndex(
            e => new { e.CustomerId, e.DeviceId },
            "IX_registration_recovery_credentials_customer_device");

        builder.HasOne(e => e.DevicePairing)
            .WithMany(pairing => pairing.RecoveryCredentials)
            .HasForeignKey(e => e.DevicePairingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_registration_recovery_credentials_device_pairings");
    }
}
