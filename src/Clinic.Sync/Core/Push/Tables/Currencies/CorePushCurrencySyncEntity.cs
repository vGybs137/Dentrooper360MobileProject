using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.Currencies;

public sealed class CorePushCurrencySyncEntity
{
    public required string Id { get; set; }

    public string? Symbol { get; set; }

    public int? Decimals { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
