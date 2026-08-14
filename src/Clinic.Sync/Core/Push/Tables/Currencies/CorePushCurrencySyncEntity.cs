using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.Currencies;

public sealed class CorePushCurrencySyncEntity : ICorePushAuditableSyncEntity
{
    public required string Id { get; set; }

    public string? Symbol { get; set; }

    public int? Decimals { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
