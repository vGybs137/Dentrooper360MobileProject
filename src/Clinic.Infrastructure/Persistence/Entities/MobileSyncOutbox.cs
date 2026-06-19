using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class MobileSyncOutbox
{
    public Guid Id { get; set; }
    public string CustomerId { get; set; } = null!;
    public Guid ProviderId { get; set; }
    public Guid EntityId { get; set; }
    public string? EntityCoreId { get; set; }

    public SyncEntityType EntityType { get; set; }
    public SyncEntityOperation Operation { get; set; }
    public string? Payload { get; set; }
    public SyncOperationStatus Status { get; set; }
    public int RetryCount { get; set; }
    public string? LastError { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }


    public virtual Provider Provider { get; set; } = null!;
}
