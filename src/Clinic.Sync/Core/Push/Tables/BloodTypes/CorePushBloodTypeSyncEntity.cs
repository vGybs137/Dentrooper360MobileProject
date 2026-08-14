using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.BloodTypes;

public sealed class CorePushBloodTypeSyncEntity
{
    public required string Id { get; set; }

    public string? Name { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
