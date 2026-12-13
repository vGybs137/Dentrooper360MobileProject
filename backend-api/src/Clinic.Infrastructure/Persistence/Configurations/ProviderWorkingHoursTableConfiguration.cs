using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class ProviderWorkingHoursTableConfiguration : IEntityTypeConfiguration<ProviderWorkingHours>
{
    public void Configure(EntityTypeBuilder<ProviderWorkingHours> builder)
    {
        builder.ToTable("provider_working_hours");

        builder.HasKey(x => x.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        builder.Property(e => e.CoreId)
            .HasMaxLength(150)
            .HasColumnName("core_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.DayOfWeek).HasColumnName("day_of_week");

        builder.Property(e => e.StartHour).HasColumnName("start_hour");

        builder.Property(e => e.EndHour).HasColumnName("end_hour");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.CreatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("created_by_provider_id");

        builder.Property(e => e.DeletedAt).HasColumnName("deleted_at");

        builder.Property(e => e.DeletedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("deleted_by_provider_id");

        builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");

        builder.Property(e => e.UpdatedByProviderId)
            .HasMaxLength(450)
            .HasColumnName("updated_by_provider_id");

        builder.Property(e => e.LastSyncedAt).HasColumnName("last_synced_at");

        builder.Property(e => e.LastModifiedAt).HasColumnName("last_modified_at");

        builder.HasIndex(e => new { e.CustomerId, e.CoreId }, "UX_provider_working_hours_customer_id_core_id")
            .IsUnique()
            .HasFilter("([core_id] IS NOT NULL)");

        builder.HasIndex(e => new { e.ProviderId, e.DayOfWeek }, "UX_provider_working_hours_provider_id_day_of_week")
            .IsUnique()
            .HasFilter("([deleted_at] IS NULL)");

        builder.HasOne(d => d.Provider).WithMany(p => p.ProviderWorkingHours)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_provider_working_hours_provider");

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.ProviderWorkingHoursCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_provider_working_hours_created_by_provider");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.ProviderWorkingHoursUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_provider_working_hours_updated_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.ProviderWorkingHoursDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_provider_working_hours_deleted_by_provider");
    }
}
