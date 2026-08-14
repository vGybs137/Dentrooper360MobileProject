using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Pull.Records;

public sealed class CorePullOutboxItem
{
    public Guid Id { get; init; }

    public SyncEntityType EntityType { get; init; }

    public Guid EntityId { get; init; }

    public SyncEntityOperation Operation { get; init; }

    public Guid? BatchId { get; init; }
}
