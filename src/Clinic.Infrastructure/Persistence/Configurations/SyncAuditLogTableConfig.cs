using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Clinic.Infrastructure.Persistence.Entities;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class SyncAuditLogTableConfig : IEntityTypeConfiguration<SyncAuditLog>
{
  public void Configure(EntityTypeBuilder<SyncAuditLog> builder)
  {
    builder.ToTable("sync_audit_logs");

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

    builder.Property(e => e.StartedAt)
      .HasColumnName("started_at");
    builder.Property(e => e.CompletedAt)
      .HasColumnName("completed_at");
    builder.Property(e => e.LastSuccessfulSyncAt)
      .HasColumnName("last_successful_sync_at");

    builder.Property(e => e.Source)
      .IsRequired()
      .HasConversion<string>()
      .HasMaxLength(20)
      .HasColumnName("source");
    builder.Property(e => e.Status)
      .IsRequired()
      .HasConversion<string>()
      .HasMaxLength(20)
      .HasColumnName("status");
    builder.Property(e => e.Error)
      .HasMaxLength(4000)
      .HasColumnName("error");

    builder.Property(e => e.CreatedCount)
      .HasColumnName("created_count");
    builder.Property(e => e.UpdatedCount)
      .HasColumnName("updated_count");
    builder.Property(e => e.DeletedCount)
      .HasColumnName("deleted_count");


    // ----------------------
    // Query indexes
    // ----------------------
    builder.HasIndex(e => new { e.CustomerId, e.Status }, "IX_sync_audit_log_customer_id_status");
    builder.HasIndex(e => new { e.CustomerId, e.LastSuccessfulSyncAt }, "IX_sync_audit_log_customer_id_last_successful_sync_at");
    builder.HasIndex(e => new { e.Source, e.Status }, "IX_sync_audit_log_source_status");
  }
}