using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class RolePermissionTableConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId)
            .HasColumnName("customer_id");

        builder.Property(e => e.RoleId)
            .HasColumnName("role_id");

        builder.Property(e => e.PermissionKey)
            .HasMaxLength(OperatorTableConfiguration.CoreIdentifierMaxLength)
            .IsRequired()
            .HasColumnName("permission_key");

        builder.Property(e => e.PermissionContext)
            .HasMaxLength(OperatorTableConfiguration.CoreIdentifierMaxLength)
            .IsRequired()
            .HasColumnName("permission_context");

        builder.Property(e => e.IsAllowed)
            .HasColumnName("is_allowed");

        builder.Property(e => e.LastSyncedAt)
            .HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt)
            .HasColumnName("last_modified_at");

        builder.HasIndex(
                e => new { e.CustomerId, e.RoleId, e.PermissionKey, e.PermissionContext },
                "UX_role_permissions_customer_role_key_context")
            .IsUnique();

        builder.HasOne(e => e.Role)
            .WithMany(role => role.RolePermissions)
            .HasForeignKey(e => new { e.CustomerId, e.RoleId })
            .HasPrincipalKey(role => new { role.CustomerId, role.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_role_permissions_role_tenant");
    }
}
