using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class OperatorSessionTableConfiguration : IEntityTypeConfiguration<OperatorSession>
{
    public void Configure(EntityTypeBuilder<OperatorSession> builder)
    {
        builder.ToTable(
            "operator_sessions",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_operator_sessions_credential_hash_not_empty",
                    "[credential_hash] <> ''");
                table.HasCheckConstraint(
                    "CK_operator_sessions_lifetime_bounds",
                    "[expires_at] <= [absolute_expires_at] AND [absolute_expires_at] >= [created_at]");
                table.HasCheckConstraint(
                    "CK_operator_sessions_operator_id_not_empty",
                    "[operator_id] <> '00000000-0000-0000-0000-000000000000'");
            });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.OperatorId).HasColumnName("operator_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.DevicePairingId).HasColumnName("device_pairing_id");

        builder.Property(e => e.DeviceId).HasColumnName("device_id");

        builder.Property(e => e.CredentialHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("credential_hash");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.LastActivityAt).HasColumnName("last_activity_at");

        builder.Property(e => e.ExpiresAt).HasColumnName("expires_at");

        builder.Property(e => e.AbsoluteExpiresAt).HasColumnName("absolute_expires_at");

        builder.Property(e => e.RevokedAt).HasColumnName("revoked_at");

        builder.Property(e => e.RevocationReason)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("revocation_reason");

        builder.Property(e => e.ConcurrencyVersion)
            .HasDefaultValue(1L)
            .IsConcurrencyToken()
            .HasColumnName("concurrency_version");

        builder.HasIndex(e => e.CredentialHash, "UX_operator_sessions_credential_hash")
            .IsUnique();

        builder.HasIndex(
            e => new { e.DevicePairingId, e.RevokedAt },
            "IX_operator_sessions_device_pairing_id_revoked_at");

        builder.HasIndex(
            e => new { e.CustomerId, e.ProviderId, e.RevokedAt },
            "IX_operator_sessions_customer_provider_revoked_at");

        builder.HasIndex(
            e => new { e.CustomerId, e.OperatorId, e.RevokedAt },
            "IX_operator_sessions_customer_operator_revoked_at");

        builder.HasIndex(e => e.ExpiresAt, "IX_operator_sessions_expires_at");

        builder.HasOne(e => e.Provider)
            .WithMany(provider => provider.OperatorSessions)
            .HasForeignKey(e => new { e.CustomerId, e.ProviderId })
            .HasPrincipalKey(provider => new { provider.CustomerId, provider.Id })
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_operator_sessions_provider_tenant");

        builder.HasOne(e => e.Operator)
            .WithMany(op => op.OperatorSessions)
            .HasForeignKey(e => new { e.CustomerId, e.OperatorId })
            .HasPrincipalKey(op => new { op.CustomerId, op.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired()
            .HasConstraintName("FK_operator_sessions_operator_tenant");

        builder.HasOne(e => e.DevicePairing)
            .WithMany(pairing => pairing.OperatorSessions)
            .HasForeignKey(e => new { e.DevicePairingId, e.CustomerId, e.DeviceId })
            .HasPrincipalKey("Id", "PrincipalCustomerId", "DeviceId")
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_operator_sessions_pairing_tenant_device");
    }
}
