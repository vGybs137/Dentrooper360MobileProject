using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Currencies;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncCurrencyRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushCurrencySyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushCurrencySyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var currenciesBySyncId = await CorePushLookups.LoadByStringId(
            _db.Currencies,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushCurrencySyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                currenciesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                currency => _db.Add(currency),
                "Currency");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static Currency Create(CorePushSyncContext context, CorePushCurrencySyncEntity entity, string coreId)
    {
        return new Currency
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            Symbol = entity.Symbol!,
            Decimals = entity.Decimals,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(Currency currency, CorePushCurrencySyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        currency.Symbol = entity.Symbol!;
        currency.Decimals = entity.Decimals;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(currency, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(currency);
    }
}
