using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class CoreSessionTableConfiguration : IEntityTypeConfiguration<CoreSession>
{
    public void Configure(EntityTypeBuilder<CoreSession> builder)
    {
        builder.ToTable(
            "core_sessions",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_core_sessions_product_id_not_empty",
                    "[product_id] <> ''");
                table.HasCheckConstraint(
                    "CK_core_sessions_expires_at",
                    "[expires_at] >= [created_at]");
            });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProductId)
            .HasMaxLength(100)
            .HasColumnName("product_id");

        builder.Property(e => e.InstallationId)
            .HasMaxLength(128)
            .HasColumnName("installation_id");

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
            e => new { e.CustomerId, e.ProductId, e.RevokedAt },
            "IX_core_sessions_customer_product_revoked_at");

        builder.HasIndex(e => e.ExpiresAt, "IX_core_sessions_expires_at");
    }
}
