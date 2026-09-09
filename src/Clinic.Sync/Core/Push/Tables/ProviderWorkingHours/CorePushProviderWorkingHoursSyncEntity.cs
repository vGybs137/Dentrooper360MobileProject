using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.ProviderWorkingHours;

public sealed class CorePushProviderWorkingHoursSyncEntity : ICorePushAuditableSyncEntity
{
    public required string Id { get; set; }

    public string? ProviderId { get; set; }

    public byte DayOfWeek { get; set; }

    public TimeOnly StartHour { get; set; }

    public TimeOnly EndHour { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
