using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;

namespace Clinic.Infrastructure.Persistence.Configurations;

public class ProviderTableConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        // ============================================================
        // Primary Key
        // ============================================================

        builder.HasKey(x => x.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        // ============================================================
        // Tenant Keys
        // ============================================================

        builder.Property(e => e.CoreId)
            .HasMaxLength(150)
            .HasColumnName("core_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        // ============================================================
        // Foreign Keys
        // ============================================================

        builder.Property(e => e.PersonId).HasColumnName("person_id");

        // ============================================================
        // Business Fields
        // ============================================================

        builder.ToTable("providers");


        builder.Property(e => e.Color).HasColumnName("color");

        builder.Property(e => e.IsLocked).HasColumnName("is_locked");

        builder.Property(e => e.LastSuccessfulLogin).HasColumnName("last_successful_login");

        builder.Property(e => e.LockedUntil).HasColumnName("locked_until");

        builder.Property(e => e.LoginAttempts).HasColumnName("login_attempts");

        builder.Property(e => e.Password)
            .IsUnicode(false)
            .HasColumnName("password");

        builder.Property(e => e.Username)
            .HasMaxLength(15)
            .IsUnicode(false)
            .HasColumnName("username");

        builder.Property(e => e.RoleId)
            .HasMaxLength(64)
            .HasColumnName("role_id");

        // ============================================================
        // Audit Fields
        // ============================================================
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(e => e.CreatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("created_by_provider_id");

        builder.Property(e => e.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Property(e => e.DeletedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("deleted_by_provider_id");

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(e => e.UpdatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("updated_by_provider_id");

        builder.Property(e => e.LastSyncedAt)
            .HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt)
            .HasColumnName("last_modified_at");

        // ============================================================
        // Indexes
        // ============================================================

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_providers_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        builder.HasIndex(e => e.RoleId)
            .HasDatabaseName("IX_providers_role_id");

        // ============================================================
        // Relationships
        // ============================================================

        builder.HasOne(d => d.Person).WithMany(p => p.Providers)
            .HasForeignKey(d => d.PersonId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_providers_person");

        builder.HasOne(d => d.Role).WithMany(p => p.Providers)
            .HasForeignKey(d => d.RoleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_providers_role");

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.ProviderCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .HasConstraintName("FK_providers_created_by_provider");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.ProviderUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_providers_updated_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.ProviderDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_providers_deleted_by_provider");

        builder.HasData(new
        {
            Id = SyncServerScope.ServerId,
            CustomerId = SyncServerScope.ServerCustomerId,
            PersonId = SyncServerScope.ServerPersonId,
            CoreId = SyncServerScope.ServerCoreId,
            Username = "server",
            // Unsalted SHA-256("server"). Synced operator passwords may instead be a salted Core hash.
            Password = "b3eacd33433b31b5252351032c9b3e7a2e7aa7738d5decdf0dd6c62680853c06",
            RoleId = Clinic.Domain.Auth.ProviderRoleIds.Admin,
            LoginAttempts = 0,
            IsLocked = false,
            CreatedAt = SyncServerScope.ServerCreatedAt,
            LastSyncedAt = SyncServerScope.ServerCreatedAt,
            LastModifiedAt = SyncServerScope.ServerCreatedAt
        });
    }
}
