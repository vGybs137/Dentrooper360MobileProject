using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ProviderRefreshTokenTableConfiguration : IEntityTypeConfiguration<ProviderRefreshToken>
{
    public void Configure(EntityTypeBuilder<ProviderRefreshToken> builder)
    {
        builder.ToTable("provider_refresh_tokens");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.TokenHash)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("token_hash");

        builder.Property(e => e.FamilyId).HasColumnName("family_id");

        builder.Property(e => e.DeviceId)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("device_id");

        builder.Property(e => e.ExpiresAt).HasColumnName("expires_at");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.RevokedAt).HasColumnName("revoked_at");

        builder.Property(e => e.ReplacedByTokenId).HasColumnName("replaced_by_token_id");

        builder.HasIndex(e => e.TokenHash, "UX_provider_refresh_tokens_token_hash")
            .IsUnique();

        builder.HasIndex(e => new { e.FamilyId, e.RevokedAt }, "IX_provider_refresh_tokens_family_id_revoked_at");

        builder.HasIndex(e => new { e.ProviderId, e.RevokedAt }, "IX_provider_refresh_tokens_provider_id_revoked_at");

        builder.HasOne(e => e.Provider)
            .WithMany(provider => provider.RefreshTokens)
            .HasForeignKey(e => e.ProviderId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_provider_refresh_tokens_provider");

        builder.HasOne(e => e.ReplacedByToken)
            .WithMany()
            .HasForeignKey(e => e.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_provider_refresh_tokens_replaced_by");
    }
}
