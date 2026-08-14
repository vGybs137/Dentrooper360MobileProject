using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientSyncEntity
{
    public required Guid Id { get; set; }

    public required string CoreId { get; set; }

    public Guid PersonId { get; set; }

    public string? CurrencyId { get; set; }

    public bool IsVip { get; set; }

    public DateTimeOffset? VipStatusDate { get; set; }

    public int Balance { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
