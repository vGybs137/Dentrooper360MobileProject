using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.CustomerDefaultCurrencies;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncCustomerDefaultCurrencyRepository(ClinicDbContext db)
    : ICorePushSyncTableRepository<CorePushCustomerDefaultCurrencySyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        CorePushSyncContext context,
        List<CorePushCustomerDefaultCurrencySyncEntity> syncEntities,
        CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] currencyIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.CurrencyId));

        CustomerDefaultCurrency? existing = await _db.CustomerDefaultCurrencies
            .FirstOrDefaultAsync(
                item => item.CustomerId == context.CustomerId,
                cancellationToken);

        Dictionary<Guid, CustomerDefaultCurrency> defaultsById = existing is null
            ? []
            : new Dictionary<Guid, CustomerDefaultCurrency> { [existing.Id] = existing };

        HashSet<string> validCurrencyIds = await CorePushLookups.LoadValidStringIds(
            _db.Currencies,
            context.CustomerId,
            currencyIds,
            cancellationToken);

        foreach (CorePushCustomerDefaultCurrencySyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (string.IsNullOrWhiteSpace(entity.CurrencyId) ||
                    !validCurrencyIds.Contains(entity.CurrencyId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_CUSTOMER_DEFAULT_CURRENCY_CURRENCY_NOT_FOUND",
                        Message =
                            $"Customer default currency for customer '{context.CustomerId}' references currency_id '{entity.CurrencyId}' that does not exist."
                    });
                    continue;
                }
            }

            if (existing is null && entity.Operation == SyncEntityOperation.Deleted)
            {
                CorePushUpsertResults.DoesNotExistSkipped(
                    context,
                    "Customer default currency",
                    context.CustomerId);
                continue;
            }

            entity.Id = existing?.Id ?? Guid.NewGuid();

            CorePushGuidKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                defaultsById,
                () => Create(context, entity),
                current => ApplyValues(current, entity, context, isUpdate: true),
                current => CorePushAudit.StampDelete(current, entity.DeletedAt, context),
                customerDefaultCurrency =>
                {
                    _db.Add(customerDefaultCurrency);
                    existing = customerDefaultCurrency;
                },
                "Customer default currency");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static CustomerDefaultCurrency Create(
        CorePushSyncContext context,
        CorePushCustomerDefaultCurrencySyncEntity entity) =>
        new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CurrencyId = entity.CurrencyId!,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

    private static void ApplyValues(
        CustomerDefaultCurrency customerDefaultCurrency,
        CorePushCustomerDefaultCurrencySyncEntity entity,
        CorePushSyncContext context,
        bool isUpdate)
    {
        customerDefaultCurrency.CurrencyId = entity.CurrencyId!;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(customerDefaultCurrency, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(customerDefaultCurrency);
    }
}
