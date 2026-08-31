using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientSyncEntity : ICorePushAuditableSyncEntity
{
    public required Guid Id { get; set; }

    public required string CoreId { get; set; }

    public Guid PersonId { get; set; }

    public string? CurrencyId { get; set; }

    public bool IsVip { get; set; }

    public DateTimeOffset? VipStatusDate { get; set; }

    public DateTimeOffset? FileDate { get; set; }

    public int Balance { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
