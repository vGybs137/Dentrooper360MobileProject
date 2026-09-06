using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class MobileSyncOutboxTableConfiguration : IEntityTypeConfiguration<MobileSyncOutbox>
{
    public void Configure(EntityTypeBuilder<MobileSyncOutbox> builder)
    {
        builder.ToTable("mobile_sync_outbox");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.EntityType)
            .HasConversion<int>()
            .HasColumnName("entity_type");

        builder.Property(e => e.EntityId)
            .HasMaxLength(150)
            .HasColumnName("entity_id");

        builder.Property(e => e.Operation)
            .HasConversion<int>()
            .HasColumnName("operation");

        builder.Property(e => e.Status)
            .HasConversion<int>()
            .HasColumnName("status");

        builder.Property(e => e.BatchId).HasColumnName("batch_id");

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.Property(e => e.ProcessedAt).HasColumnName("processed_at");

        builder.Property(e => e.ErrorCode)
            .HasMaxLength(150)
            .HasColumnName("error_code");

        builder.Property(e => e.ErrorMessage)
            .HasMaxLength(2000)
            .HasColumnName("error_message");

        builder.HasIndex(e => new { e.CustomerId, e.Status, e.EntityType }, "IX_mobile_sync_outbox_customer_status_entity_type");

        builder.HasIndex(e => e.BatchId, "IX_mobile_sync_outbox_batch_id");
    }
}
