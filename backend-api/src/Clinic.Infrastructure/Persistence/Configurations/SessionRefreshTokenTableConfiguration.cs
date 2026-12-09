using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class SessionRefreshTokenTableConfiguration : IEntityTypeConfiguration<SessionRefreshToken>
{
    public void Configure(EntityTypeBuilder<SessionRefreshToken> builder)
    {
        builder.ToTable("session_refresh_tokens");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.TokenKind)
            .HasMaxLength(32)
            .IsUnicode(false)
            .HasColumnName("token_kind");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProductId)
            .HasMaxLength(100)
            .HasColumnName("product_id");

        builder.Property(e => e.DeviceId).HasColumnName("device_id");

        builder.Property(e => e.SessionId).HasColumnName("session_id");

        builder.Property(e => e.TokenHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("token_hash");

        builder.Property(e => e.ExpiresAt).HasColumnName("expires_at");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.RevokedAt).HasColumnName("revoked_at");

        builder.Property(e => e.ReplacedByTokenId).HasColumnName("replaced_by_token_id");

        builder.HasIndex(e => e.TokenHash, "UX_session_refresh_tokens_token_hash")
            .IsUnique();

        builder.HasIndex(
            e => new { e.SessionId, e.RevokedAt },
            "IX_session_refresh_tokens_session_id_revoked_at");
    }
}
