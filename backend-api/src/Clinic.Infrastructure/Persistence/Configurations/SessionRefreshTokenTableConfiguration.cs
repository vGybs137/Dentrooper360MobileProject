using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class SessionRefreshTokenTableConfiguration : IEntityTypeConfiguration<SessionRefreshToken>
{
    public void Configure(EntityTypeBuilder<SessionRefreshToken> builder)
    {
        builder.ToTable(
            "session_refresh_tokens",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_session_refresh_tokens_token_hash_not_empty",
                    "[token_hash] <> ''");
                table.HasCheckConstraint(
                    "CK_session_refresh_tokens_kind_binding",
                    "([token_kind] = 'core_refresh' AND [core_session_id] IS NOT NULL AND [device_session_id] IS NULL AND [device_pairing_id] IS NULL AND [device_id] IS NULL) OR ([token_kind] = 'device_refresh' AND [device_session_id] IS NOT NULL AND [core_session_id] IS NULL AND [device_pairing_id] IS NOT NULL AND [device_id] IS NOT NULL)");
            });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.TokenKind)
            .HasMaxLength(32)
            .IsUnicode(false)
            .HasColumnName("token_kind");

        builder.Property(e => e.SessionId).HasColumnName("session_id");

        builder.Property(e => e.CoreSessionId).HasColumnName("core_session_id");

        builder.Property(e => e.DeviceSessionId).HasColumnName("device_session_id");

        builder.Property(e => e.DevicePairingId).HasColumnName("device_pairing_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProductId)
            .HasMaxLength(100)
            .HasColumnName("product_id");

        builder.Property(e => e.InstallationId)
            .HasMaxLength(128)
            .HasColumnName("installation_id");

        builder.Property(e => e.DeviceId).HasColumnName("device_id");

        builder.Property(e => e.TokenHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("token_hash");

        builder.Property(e => e.ExpiresAt).HasColumnName("expires_at");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.ConsumedAt).HasColumnName("consumed_at");

        builder.Property(e => e.RevokedAt).HasColumnName("revoked_at");

        builder.Property(e => e.ReplacedByTokenId).HasColumnName("replaced_by_token_id");

        builder.Property(e => e.ConcurrencyVersion)
            .HasDefaultValue(1L)
            .IsConcurrencyToken()
            .HasColumnName("concurrency_version");

        builder.HasIndex(e => e.TokenHash, "UX_session_refresh_tokens_token_hash")
            .IsUnique();

        builder.HasIndex(e => e.SessionId, "UX_session_refresh_tokens_active_session")
            .IsUnique()
            .HasFilter("[revoked_at] IS NULL");

        builder.HasIndex(
            e => new { e.SessionId, e.RevokedAt },
            "IX_session_refresh_tokens_session_id_revoked_at");

        builder.HasIndex(e => e.CoreSessionId, "IX_session_refresh_tokens_core_session_id");

        builder.HasIndex(e => e.DeviceSessionId, "IX_session_refresh_tokens_device_session_id");

        builder.HasOne(e => e.CoreSession)
            .WithMany(session => session.RefreshTokens)
            .HasForeignKey(e => e.CoreSessionId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_session_refresh_tokens_core_sessions");

        builder.HasOne(e => e.DeviceSession)
            .WithMany(session => session.RefreshTokens)
            .HasForeignKey(e => e.DeviceSessionId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_session_refresh_tokens_device_sessions");
    }
}
