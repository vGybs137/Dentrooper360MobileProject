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

    /// <summary>
    /// Authenticated operator who originated the mutation. Null only on legacy
    /// unattributed rows, which fail closed and are never claimed for Core pull.
    /// </summary>
    public Guid? OperatorId { get; set; }

    /// <summary>
    /// Trusted Core <c>CodeOperateur</c> captured at accept time. Not a client-supplied author.
    /// </summary>
    public string? OperatorCoreId { get; set; }

    /// <summary>
    /// Original session branch. Remains null until P3-02 and P3-07 provide session branch.
    /// </summary>
    public Guid? BranchId { get; set; }

    /// <summary>
    /// Originating clinical session. Traceability metadata only; session expiry, logout
    /// or deletion must not delete the pending operation.
    /// </summary>
    public Guid? OperatorSessionId { get; set; }

    /// <summary>
    /// Frozen clinical payload captured at claim time. Retries reuse this JSON so a
    /// Processing operation cannot change its payload across retries. Cleared when the
    /// operation is Completed to limit clinical-data retention.
    /// </summary>
    public string? ClaimedPayload { get; set; }

    public Operator? Operator { get; set; }
}
