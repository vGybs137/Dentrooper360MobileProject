using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.ServiceStatuses;

public sealed class CorePushServiceStatusSyncEntity
{
    public required string Id { get; set; }

    public string? NameEn { get; set; }

    public string? NameAr { get; set; }

    public string? NameFr { get; set; }

    public int? Color { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
