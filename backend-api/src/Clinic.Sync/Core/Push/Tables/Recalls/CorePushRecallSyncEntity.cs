using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Recalls;

public sealed class CorePushRecallSyncEntity : ICorePushAuditableSyncEntity
{
    public required string Id { get; set; }

    public required string CoreId { get; set; }

    public required string ProviderId { get; set; }

    public Guid PatientId { get; set; }

    public Guid? AppointmentId { get; set; }

    public string? ServiceCode { get; set; }

    public required string ServiceNameEn { get; set; }

    public string? ServiceNameAr { get; set; }

    public string? ServiceNameFr { get; set; }

    public int Interval { get; set; }

    public int ReminderInterval { get; set; }

    public DateTimeOffset Date { get; set; }

    public DateTimeOffset DueDate { get; set; }

    public string? Note { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
