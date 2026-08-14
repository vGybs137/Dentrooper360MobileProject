using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Appointments;

public sealed class CorePushAppointmentSyncEntity : ICorePushAuditableSyncEntity
{
    public required Guid Id { get; set; }

    public required string CoreId { get; set; }

    public required string ProviderId { get; set; }

    public Guid? PatientId { get; set; }

    public string? TypeId { get; set; }

    public string? LocationId { get; set; }

    public required string Subject { get; set; }

    public required string Status { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset StartTime { get; set; }

    public DateTimeOffset EndTime { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
