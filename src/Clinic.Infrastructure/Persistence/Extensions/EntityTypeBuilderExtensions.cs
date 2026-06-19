using Clinic.Infrastructure.Persistence.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Extensions;

internal static class EntityTypeBuilderExtensions
{
  public static void MapCoreEntity<T>(this EntityTypeBuilder<T> builder)
    where T : CoreEntity
  {
    var table = builder.Metadata.GetTableName() ?? typeof(T).Name.ToLowerInvariant();

    builder.HasKey(e => e.Id);

    builder.Property(e => e.Id)
      .ValueGeneratedNever()
      .HasColumnName("id");

    builder.Property(e => e.CoreId)
      .HasMaxLength(200)
      .HasColumnName("core_id");

    builder.Property(e => e.CustomerId)
      .IsRequired()
      .HasMaxLength(200)
      .HasColumnName("customer_id");

    builder.HasIndex(e => e.CustomerId, $"UX_{table}_customer_id");

    builder.HasIndex(e => new { e.CustomerId, e.CoreId }, $"UX_{table}_customer_core_id")
      .IsUnique()
      .HasFilter("[core_id] IS NOT NULL");
  }

  public static void MapSyncableEntity<T>(this EntityTypeBuilder<T> builder)
    where T : SyncEntity
  {
    var table = builder.Metadata.GetTableName() ?? typeof(T).Name.ToLowerInvariant();

    builder.MapCoreEntity();

    builder.Property(e => e.ServerChangedAt)
      .IsRequired()
      .HasColumnName("server_changed_at");

    builder.Property(e => e.SyncOperation)
      .IsRequired()
      .HasConversion<string>()
      .HasMaxLength(20)
      .HasColumnName("sync_operation");

    builder.Property(e => e.Version)
      .IsRequired()
      .HasDefaultValue(1)
      .HasColumnName("version");

    builder.HasIndex(e => new { e.CustomerId, e.ServerChangedAt }, $"IX_{table}_customer_server_changed_at");
  }

  public static void MapAuditableEntity<T>(this EntityTypeBuilder<T> builder)
    where T : AuditEntity
  {
    builder.MapSyncableEntity();

    builder.Property(e => e.CreatedAt)
      .IsRequired()
      .HasColumnName("created_at");

    builder.Property(e => e.CreatedByProviderId)
      .HasColumnName("created_by_provider_id");

    builder.Property(e => e.ModifiedAt)
      .HasColumnName("modified_at");

    builder.Property(e => e.ModifiedByProviderId)
      .HasColumnName("modified_by_provider_id");

    builder.Property(e => e.DeletedAt)
      .HasColumnName("deleted_at");

    builder.Property(e => e.DeletedByProviderId)
      .HasColumnName("deleted_by_provider_id");
  }
}