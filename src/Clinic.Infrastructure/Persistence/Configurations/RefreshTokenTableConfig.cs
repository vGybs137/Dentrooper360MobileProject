using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenTableConfig : IEntityTypeConfiguration<RefreshToken>
{
  public void Configure(EntityTypeBuilder<RefreshToken> builder)
  {
    builder.ToTable("refresh_tokens");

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
      .IsRequired()
      .HasMaxLength(200)
      .HasColumnName("customer_id");
    builder.Property(e => e.ProviderId)
      .HasColumnName("provider_id");
    builder.Property(e => e.ReplacedByTokenId)
      .HasColumnName("replaced_by_token_id");

    builder.Property(e => e.TokenHash)
      .HasMaxLength(64)
      .HasColumnName("token_hash");

    builder.Property(e => e.CreatedAtUtc)
      .HasColumnName("created_at_utc");
    builder.Property(e => e.ExpiresAtUtc)
      .HasColumnName("expires_at_utc");
    builder.Property(e => e.RevokedAtUtc)
      .HasColumnName("revoked_at_utc");


    // ----------------------
    // Query indexes
    // ----------------------
    builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "IX_refresh_tokens_customer_id_provider_id");

    builder.HasIndex(e => e.ProviderId, "IX_refresh_tokens_provider_id");
    builder.HasIndex(e => e.TokenHash, "IX_refresh_tokens_token_hash")
      .IsUnique();

    // ----------------------
    // Relationships
    // ----------------------
    builder.HasOne(d => d.Provider)
      .WithMany(p => p.RefreshTokens)
      .HasForeignKey(d => d.ProviderId);
  }
}