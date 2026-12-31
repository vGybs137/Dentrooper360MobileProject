using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class MobileSyncOutboxTableConfiguration : IEntityTypeConfiguration<MobileSyncOutbox>
{
    public const int OperatorCoreIdMaxLength = 150;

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

        builder.Property(e => e.OperatorId).HasColumnName("operator_id");

        builder.Property(e => e.OperatorCoreId)
            .HasMaxLength(OperatorCoreIdMaxLength)
            .HasColumnName("operator_core_id");

        builder.Property(e => e.BranchId).HasColumnName("branch_id");

        builder.Property(e => e.OperatorSessionId).HasColumnName("operator_session_id");

        builder.Property(e => e.ClaimedPayload).HasColumnName("claimed_payload");

        builder.HasIndex(e => new { e.CustomerId, e.Status, e.EntityType }, "IX_mobile_sync_outbox_customer_status_entity_type");

        builder.HasIndex(e => e.BatchId, "IX_mobile_sync_outbox_batch_id");

        builder.HasIndex(e => new { e.CustomerId, e.EntityType, e.EntityId }, "UX_mobile_sync_outbox_pending_entity")
            .IsUnique()
            .HasFilter("[status] = 0");

        builder.HasIndex(e => new { e.CustomerId, e.EntityType, e.EntityId }, "UX_mobile_sync_outbox_processing_entity")
            .IsUnique()
            .HasFilter("[status] = 1");

        builder.HasOne(e => e.Operator)
            .WithMany()
            .HasForeignKey(e => new { e.CustomerId, e.OperatorId })
            .HasPrincipalKey(op => new { op.CustomerId, op.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false)
            .HasConstraintName("FK_mobile_sync_outbox_operator_tenant");
    }
}
