using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class OperatorTableConfiguration : IEntityTypeConfiguration<Operator>
{
    public const int CoreIdentifierMaxLength = 150;
    public const int UsernameMaxLength = 150;
    public const int DisplayNameMaxLength = 200;

    public void Configure(EntityTypeBuilder<Operator> builder)
    {
        builder.ToTable("operators");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId)
            .HasColumnName("customer_id");

        builder.Property(e => e.CoreId)
            .HasMaxLength(CoreIdentifierMaxLength)
            .IsRequired()
            .HasColumnName("core_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.Username)
            .HasMaxLength(UsernameMaxLength)
            .IsRequired()
            .HasColumnName("username");

        builder.Property(e => e.DisplayName)
            .HasMaxLength(DisplayNameMaxLength)
            .HasColumnName("display_name");

        builder.Property(e => e.Password)
            .IsRequired()
            .IsUnicode(false)
            .HasColumnName("password");

        builder.Property(e => e.RoleId)
            .HasColumnName("role_id");

        builder.Property(e => e.CanManageAllLocations)
            .HasColumnName("can_manage_all_locations");

        builder.Property(e => e.CanManageProviderLocations)
            .HasColumnName("can_manage_provider_locations");

        builder.Property(e => e.IsActive)
            .HasColumnName("is_active");

        builder.Property(e => e.IsAccountEnabled)
            .HasColumnName("is_account_enabled");

        builder.Property(e => e.IsLocked)
            .HasColumnName("is_locked");

        builder.Property(e => e.HasExpiry)
            .HasColumnName("has_expiry");

        builder.Property(e => e.ExpiresAt)
            .HasColumnName("expires_at");

        builder.Property(e => e.FailedLoginAttempts)
            .HasDefaultValue(0)
            .HasColumnName("failed_login_attempts");

        builder.Property(e => e.LockedUntil)
            .HasColumnName("locked_until");

        builder.Property(e => e.LastSuccessfulLoginAt)
            .HasColumnName("last_successful_login_at");

        builder.Property(e => e.LastSyncedAt)
            .HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt)
            .HasColumnName("last_modified_at");

        builder.HasAlternateKey(e => new { e.CustomerId, e.Id })
            .HasName("AK_operators_customer_id_id");

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_operators_customer_id_core_id")
            .IsUnique();

        builder.HasIndex(e => new { e.CustomerId, e.Username }, "IX_operators_customer_id_username");

        builder.HasIndex(e => new { e.CustomerId, e.RoleId }, "IX_operators_customer_id_role_id");

        builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "IX_operators_customer_id_provider_id");

        builder.HasOne(e => e.Role)
            .WithMany(role => role.Operators)
            .HasForeignKey(e => new { e.CustomerId, e.RoleId })
            .HasPrincipalKey(role => new { role.CustomerId, role.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_operators_role_tenant");

        builder.HasOne(e => e.Provider)
            .WithMany(provider => provider.Operators)
            .HasForeignKey(e => new { e.CustomerId, e.ProviderId })
            .HasPrincipalKey(provider => new { provider.CustomerId, provider.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false)
            .HasConstraintName("FK_operators_provider_tenant");
    }
}
