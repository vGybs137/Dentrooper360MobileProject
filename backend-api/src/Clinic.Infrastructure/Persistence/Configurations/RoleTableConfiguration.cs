using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class RoleTableConfiguration : IEntityTypeConfiguration<Role>
{
    /// <summary>
    /// Provisional backend length for role display names. Matches operator
    /// <c>display_name</c> storage. Not a claim about Core <c>ROL_NAME</c> length.
    /// </summary>
    public const int NameMaxLength = 200;

    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId)
            .HasColumnName("customer_id");

        builder.Property(e => e.CoreId)
            .HasMaxLength(OperatorTableConfiguration.CoreIdentifierMaxLength)
            .IsRequired()
            .HasColumnName("core_id");

        builder.Property(e => e.Name)
            .HasMaxLength(NameMaxLength)
            .HasColumnName("name");

        builder.Property(e => e.Description)
            .HasColumnName("description");

        builder.Property(e => e.LastSyncedAt)
            .HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt)
            .HasColumnName("last_modified_at");

        builder.HasAlternateKey(e => new { e.CustomerId, e.Id })
            .HasName("AK_roles_customer_id_id");

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_roles_customer_id_core_id")
            .IsUnique();
    }
}
