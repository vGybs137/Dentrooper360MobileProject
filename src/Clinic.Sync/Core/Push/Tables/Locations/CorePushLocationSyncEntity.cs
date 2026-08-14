using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.Locations;

public sealed class CorePushLocationSyncEntity
{
    public required string Id { get; set; }

    public string? NameEn { get; set; }

    public string? NameAr { get; set; }

    public string? NameFr { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
