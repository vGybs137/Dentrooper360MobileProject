using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Currencies;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncCurrencyRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushCurrencySyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushCurrencySyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var currenciesBySyncId = await _db.Currencies
            .Where(currency =>
                currency.CustomerId == context.CustomerId &&
                syncIds.Contains(currency.Id))
            .ToDictionaryAsync(
                currency => currency.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushCurrencySyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, currenciesBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, currenciesBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, currenciesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushCurrencySyncEntity entity, Dictionary<string, Currency> currenciesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (currenciesBySyncId.TryGetValue(entity.Id, out var existingCurrency))
        {
            ApplyValues(existingCurrency, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Currency", entity.Id);
            return;
        }

        Currency currency = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(currency);
        currenciesBySyncId.Add(entity.Id, currency);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushCurrencySyncEntity entity, Dictionary<string, Currency> currenciesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!currenciesBySyncId.TryGetValue(entity.Id, out var existingCurrency))
        {
            Currency currency = Create(context, entity, coreId);
            CorePushUpsertResults.DoesNotExistCreated(context, "Currency", entity.Id);
            _db.Add(currency);
            currenciesBySyncId.Add(entity.Id, currency);
            return;
        }

        ApplyValues(existingCurrency, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushCurrencySyncEntity entity, Dictionary<string, Currency> currenciesBySyncId)
    {
        if (!currenciesBySyncId.TryGetValue(entity.Id, out var currency))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Currency", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(currency, context.SyncTimestamp);
        context.Results.AddDeleted();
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
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(Currency currency, CorePushCurrencySyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        currency.Symbol = entity.Symbol!;
        currency.Decimals = entity.Decimals;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(currency, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(currency);
    }
}
