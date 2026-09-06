using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class MobileSyncOutbox
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public SyncEntityType EntityType { get; set; }

    public string EntityId { get; set; } = null!;

    public SyncEntityOperation Operation { get; set; }

    public SyncOperationStatus Status { get; set; }

    public Guid? BatchId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorMessage { get; set; }
}
