using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class MobileSyncOutboxTableConfig : IEntityTypeConfiguration<MobileSyncOutbox>
{
    public void Configure(EntityTypeBuilder<MobileSyncOutbox> builder)
    {
        builder.ToTable("mobile_sync_outbox");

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
            .HasMaxLength(200)
            .HasColumnName("customer_id");
        builder.Property(e => e.ProviderId)
            .HasColumnName("provider_id");
        builder.Property(e => e.EntityId)
            .HasColumnName("entity_id");
        builder.Property(e => e.EntityCoreId)
            .HasMaxLength(200)
            .HasColumnName("entity_core_id");

        builder.Property(e => e.EntityType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasColumnName("entity_type");
        builder.Property(e => e.Operation)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasColumnName("operation");
        builder.Property(e => e.Payload)
            .HasColumnName("payload");
        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasColumnName("status");
        builder.Property(e => e.RetryCount)
            .HasColumnName("retry_count");
        builder.Property(e => e.LastError)
            .HasMaxLength(4000)
            .HasColumnName("last_error");

        // ----------------------
        // Audit fields
        // ----------------------
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at");
        builder.Property(e => e.ProcessedAt)
            .HasColumnName("processed_at");

        // ----------------------
        // Query indexes
        // ----------------------
        builder.HasIndex(e => new { e.CustomerId, e.Status }, "IX_mobile_sync_outbox_customer_id_status");
        builder.HasIndex(e => e.EntityType, "IX_mobile_sync_outbox_entity_type");
        builder.HasIndex(e => new { e.ProviderId, e.Status }, "IX_mobile_sync_outbox_provider_id_status");
        builder.HasIndex(e => new { e.Status, e.CreatedAt }, "IX_mobile_sync_outbox_status_created_at");

        // ----------------------
        // Relationships
        // ----------------------
        builder.HasOne(d => d.Provider).WithMany(p => p.MobileSyncOutboxes)
            .HasForeignKey(d => d.ProviderId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}