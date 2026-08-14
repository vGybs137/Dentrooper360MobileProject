using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Providers;

public sealed class CorePushProviderSyncEntity : ICorePushAuditableSyncEntity
{
    public required string Id { get; set; }

    public required string CoreId { get; set; }

    public Guid PersonId { get; set; }

    public string? Username { get; set; }

    public string? Password { get; set; }

    public int? Color { get; set; }

    public TimeOnly WorkingHoursStart { get; set; }

    public TimeOnly WorkingHoursEnd { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
