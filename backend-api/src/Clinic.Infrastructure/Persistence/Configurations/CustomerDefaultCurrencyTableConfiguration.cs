using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class CustomerDefaultCurrencyTableConfiguration : IEntityTypeConfiguration<CustomerDefaultCurrency>
{
    public void Configure(EntityTypeBuilder<CustomerDefaultCurrency> builder)
    {
        builder.ToTable("customer_default_currencies");

        builder.HasKey(x => x.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.CurrencyId)
            .HasMaxLength(450)
            .HasColumnName("currency_id");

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

        builder.HasIndex(e => e.CustomerId, "UX_customer_default_currencies_customer_id")
            .IsUnique()
            .HasFilter("([deleted_at] IS NULL)");

        builder.HasOne(d => d.Currency).WithMany(p => p.CustomerDefaultCurrencies)
            .HasForeignKey(d => d.CurrencyId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_customer_default_currencies_currency");

        builder.HasOne(d => d.CreatedByProvider).WithMany(p => p.CustomerDefaultCurrencyCreatedByProviders)
            .HasForeignKey(d => d.CreatedByProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_customer_default_currencies_created_by_provider");

        builder.HasOne(d => d.UpdatedByProvider).WithMany(p => p.CustomerDefaultCurrencyUpdatedByProviders)
            .HasForeignKey(d => d.UpdatedByProviderId)
            .HasConstraintName("FK_customer_default_currencies_updated_by_provider");

        builder.HasOne(d => d.DeletedByProvider).WithMany(p => p.CustomerDefaultCurrencyDeletedByProviders)
            .HasForeignKey(d => d.DeletedByProviderId)
            .HasConstraintName("FK_customer_default_currencies_deleted_by_provider");
    }
}
