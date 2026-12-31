using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Pull.Records;

public sealed class CorePullOutboxItem
{
    public Guid Id { get; init; }

    public SyncEntityType EntityType { get; init; }

    public string EntityId { get; init; } = null!;

    public SyncEntityOperation Operation { get; init; }

    public Guid? BatchId { get; init; }

    public Guid? OperatorId { get; init; }

    public string? OperatorCoreId { get; init; }

    public Guid? BranchId { get; init; }

    public Guid? OperatorSessionId { get; init; }

    public string? ClaimedPayload { get; init; }
}
