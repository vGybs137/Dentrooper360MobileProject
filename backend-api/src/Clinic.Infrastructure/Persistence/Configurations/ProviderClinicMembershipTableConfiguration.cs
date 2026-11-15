using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ProviderClinicMembershipTableConfiguration
    : IEntityTypeConfiguration<ProviderClinicMembership>
{
    public void Configure(EntityTypeBuilder<ProviderClinicMembership> builder)
    {
        builder.ToTable("provider_clinic_memberships");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.AccountId).HasColumnName("account_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.ClinicDisplayName)
            .HasMaxLength(200)
            .HasColumnName("clinic_display_name");

        builder.Property(e => e.SyncScope)
            .HasColumnName("sync_scope");

        builder.Property(e => e.ScopeVersion)
            .HasColumnName("scope_version");

        builder.Property(e => e.IsActive)
            .HasColumnName("is_active");

        builder.Property(e => e.CreatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("created_by_provider_id");

        builder.Property(e => e.UpdatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("updated_by_provider_id");

        builder.Property(e => e.DeletedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("deleted_by_provider_id");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");
        builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        builder.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        builder.Property(e => e.LastSyncedAt).HasColumnName("last_synced_at");
        builder.Property(e => e.LastModifiedAt).HasColumnName("last_modified_at");

        builder.HasIndex(e => new { e.CustomerId, e.ProviderId }, "UX_provider_clinic_memberships_customer_provider")
            .IsUnique()
            .HasFilter("([deleted_at] IS NULL)");

        builder.HasIndex(e => e.AccountId, "IX_provider_clinic_memberships_account_id");

        builder.HasOne(e => e.Provider)
            .WithMany()
            .HasForeignKey(e => e.ProviderId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_provider_clinic_memberships_provider");
    }
}
