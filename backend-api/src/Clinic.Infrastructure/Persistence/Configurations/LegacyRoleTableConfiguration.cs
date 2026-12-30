using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class LegacyRoleTableConfiguration : IEntityTypeConfiguration<LegacyRole>
{
    public void Configure(EntityTypeBuilder<LegacyRole> builder)
    {
        builder.ToTable("legacy_roles");

        builder.HasKey(role => role.Id);

        builder.Property(role => role.Id)
            .HasMaxLength(64)
            .HasColumnName("id");

        builder.Property(role => role.Name)
            .HasMaxLength(100)
            .IsRequired()
            .HasColumnName("name");

        builder.Property(role => role.NormalizedName)
            .HasMaxLength(100)
            .IsRequired()
            .HasColumnName("normalized_name");

        builder.Property(role => role.SyncScope)
            .HasColumnName("sync_scope")
            .HasConversion<byte>()
            .IsRequired();

        builder.HasIndex(role => role.NormalizedName)
            .IsUnique()
            .HasDatabaseName("UX_legacy_roles_normalized_name");

        builder.HasData(
            new LegacyRole
            {
                Id = ProviderRoleIds.Reception,
                Name = "Reception",
                NormalizedName = ProviderRoleNormalizedNames.Reception,
                SyncScope = MobileSyncScope.FullClinic
            },
            new LegacyRole
            {
                Id = ProviderRoleIds.Admit,
                Name = "Admit",
                NormalizedName = ProviderRoleNormalizedNames.Admit,
                SyncScope = MobileSyncScope.FullClinic
            },
            new LegacyRole
            {
                Id = ProviderRoleIds.Admin,
                Name = "Admin",
                NormalizedName = ProviderRoleNormalizedNames.Admin,
                SyncScope = MobileSyncScope.FullClinic
            },
            new LegacyRole
            {
                Id = ProviderRoleIds.Provider,
                Name = "Provider",
                NormalizedName = ProviderRoleNormalizedNames.Provider,
                SyncScope = MobileSyncScope.ProviderPanel
            });
    }
}
