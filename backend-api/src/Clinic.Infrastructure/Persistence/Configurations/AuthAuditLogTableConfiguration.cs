using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

public sealed class AuthAuditLogTableConfiguration : IEntityTypeConfiguration<AuthAuditLog>
{
    public void Configure(EntityTypeBuilder<AuthAuditLog> builder)
    {
        builder.ToTable("auth_audit_logs");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(e => e.EventType)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("event_type");

        builder.Property(e => e.OccurredAt).HasColumnName("occurred_at");

        builder.Property(e => e.ProviderId)
            .HasMaxLength(450)
            .HasColumnName("provider_id");

        builder.Property(e => e.OperatorId)
            .HasColumnName("operator_id");

        builder.Property(e => e.AccountId)
            .HasMaxLength(450)
            .HasColumnName("account_id");

        builder.Property(e => e.CustomerId).HasColumnName("customer_id");

        builder.Property(e => e.FromCustomerId).HasColumnName("from_customer_id");

        builder.Property(e => e.ToCustomerId).HasColumnName("to_customer_id");

        builder.Property(e => e.DeviceId)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("device_id");

        builder.Property(e => e.SessionId)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("session_id");

        builder.Property(e => e.Succeeded).HasColumnName("succeeded");

        builder.Property(e => e.FailureReason)
            .HasMaxLength(128)
            .IsUnicode(false)
            .HasColumnName("failure_reason");

        builder.Property(e => e.IpAddress)
            .HasMaxLength(64)
            .IsUnicode(false)
            .HasColumnName("ip_address");

        builder.Property(e => e.MetadataJson)
            .HasMaxLength(2000)
            .HasColumnName("metadata_json");

        builder.HasIndex(e => e.OccurredAt, "IX_auth_audit_logs_occurred_at");

        builder.HasIndex(
            e => new { e.EventType, e.OccurredAt },
            "IX_auth_audit_logs_event_type_occurred_at");

        builder.HasIndex(
            e => new { e.CustomerId, e.OccurredAt },
            "IX_auth_audit_logs_customer_id_occurred_at");

        builder.HasIndex(
            e => new { e.ProviderId, e.OccurredAt },
            "IX_auth_audit_logs_provider_id_occurred_at");

        builder.HasIndex(
            e => new { e.OperatorId, e.OccurredAt },
            "IX_auth_audit_logs_operator_id_occurred_at");

        builder.HasIndex(
            e => new { e.DeviceId, e.OccurredAt },
            "IX_auth_audit_logs_device_id_occurred_at");
    }
}
