using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class SyncAuditLog
{
  public Guid Id { get; set; }
  public required string CustomerId { get; set; }

  public DateTimeOffset StartedAt { get; set; }
  public DateTimeOffset? CompletedAt { get; set; }
  public DateTimeOffset? LastSuccessfulSyncAt { get; set; }

  public SyncOperationSource Source { get; set; }
  public SyncOperationStatus Status { get; set; }
  public string? Error { get; set; }

  public int CreatedCount { get; set; }
  public int UpdatedCount { get; set; }
  public int DeletedCount { get; set; }
}