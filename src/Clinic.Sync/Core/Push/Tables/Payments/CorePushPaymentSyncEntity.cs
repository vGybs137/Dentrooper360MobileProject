using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Payments;

public sealed class CorePushPaymentSyncEntity : ICorePushAuditableSyncEntity
{
    public required string Id { get; set; }

    public required string CoreId { get; set; }

    public required string ProviderId { get; set; }

    public Guid PatientId { get; set; }

    public required string TypeId { get; set; }

    public required string MethodId { get; set; }

    public required string CurrencyId { get; set; }

    public required string StatusId { get; set; }

    public int Amount { get; set; }

    public DateTimeOffset Date { get; set; }

    public DateTimeOffset? PostedDate { get; set; }

    public string? Description { get; set; }

    public bool IsPosted { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
