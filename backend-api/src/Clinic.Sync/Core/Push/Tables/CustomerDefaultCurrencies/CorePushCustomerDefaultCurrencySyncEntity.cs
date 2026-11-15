using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Sync.Core.Push.Tables.CustomerDefaultCurrencies;

public sealed class CorePushCustomerDefaultCurrencySyncEntity : ICorePushAuditableSyncEntity
{
    public Guid Id { get; set; }

    public string? CurrencyId { get; set; }

    public DateTimeOffset? CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
