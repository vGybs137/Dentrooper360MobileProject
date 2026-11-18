using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Payments;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] paymentIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));

        var liveEntities = syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.PatientId));
        string[] typeIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.TypeId));
        string[] methodIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.MethodId));
        string[] currencyIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.CurrencyId));

        var paymentsById = await CorePushLookups.LoadByStringId(
            _db.Payments,
            context.CustomerId,
            paymentIds,
            cancellationToken);

        HashSet<string> validProviderIds = await CorePushLookups.LoadValidStringIds(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);
        HashSet<Guid> validPatientIds = await CorePushLookups.LoadValidGuidIds(
            _db.Patients,
            context.CustomerId,
            patientIds,
            cancellationToken);
        HashSet<string> validTypeIds = await CorePushLookups.LoadValidStringIds(
            _db.PaymentTypes,
            context.CustomerId,
            typeIds,
            cancellationToken);
        HashSet<string> validMethodIds = await CorePushLookups.LoadValidStringIds(
            _db.PaymentMethods,
            context.CustomerId,
            methodIds,
            cancellationToken);
        HashSet<string> validCurrencyIds = await CorePushLookups.LoadValidStringIds(
            _db.Currencies,
            context.CustomerId,
            currencyIds,
            cancellationToken);

        await EnsureMissingCurrenciesAsync(context, liveEntities, validCurrencyIds, cancellationToken);

        foreach (CorePushPaymentSyncEntity entity in syncEntities)
        {
            if (TryOmitNegativeAmount(context, entity, paymentsById))
                continue;

            if (entity.Operation != SyncEntityOperation.Deleted &&
                !TryValidateRequiredForeignKeys(
                    context,
                    entity,
                    validProviderIds,
                    validPatientIds,
                    validTypeIds,
                    validMethodIds,
                    validCurrencyIds))
            {
                continue;
            }

            CorePushStringKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                paymentsById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                payment => _db.Add(payment),
                "Payment");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushPaymentSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] paymentIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));

        var liveEntities = syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.PatientId));
        string[] typeIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.TypeId));
        string[] methodIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.MethodId));
        string[] currencyIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.CurrencyId));

        var paymentsById = await CorePushLookups.LoadByStringId(
            _db.Payments,
            context.CustomerId,
            paymentIds,
            cancellationToken);

        HashSet<string> validProviderIds = await CorePushLookups.LoadValidStringIds(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);
        HashSet<Guid> validPatientIds = await CorePushLookups.LoadValidGuidIds(
            _db.Patients,
            context.CustomerId,
            patientIds,
            cancellationToken);
        HashSet<string> validTypeIds = await CorePushLookups.LoadValidStringIds(
            _db.PaymentTypes,
            context.CustomerId,
            typeIds,
            cancellationToken);
        HashSet<string> validMethodIds = await CorePushLookups.LoadValidStringIds(
            _db.PaymentMethods,
            context.CustomerId,
            methodIds,
            cancellationToken);
        HashSet<string> validCurrencyIds = await CorePushLookups.LoadValidStringIds(
            _db.Currencies,
            context.CustomerId,
            currencyIds,
            cancellationToken);

        await EnsureMissingCurrenciesAsync(context, liveEntities, validCurrencyIds, cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Payment> rows = new(syncEntities.Count);

        foreach (CorePushPaymentSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (TryOmitNegativeAmount(context, entity, paymentsById))
                continue;

            if (!TryValidateRequiredForeignKeys(
                    context,
                    entity,
                    validProviderIds,
                    validPatientIds,
                    validTypeIds,
                    validMethodIds,
                    validCurrencyIds))
            {
                continue;
            }

            if (paymentsById.TryGetValue(entity.Id, out Payment? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Payment created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            paymentsById[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "payments",
            CoreFirstSyncBulkColumns.Payments,
            rows,
            payment =>
            [
                payment.Id,
                payment.CoreId,
                payment.CustomerId,
                payment.ProviderId,
                payment.PatientId,
                payment.TypeId,
                payment.MethodId,
                payment.CurrencyId,
                payment.Amount,
                payment.Date,
                payment.Description,
                payment.IsActive,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    payment.CreatedByProviderId,
                    payment.UpdatedByProviderId,
                    payment.DeletedByProviderId,
                    payment.CreatedAt,
                    payment.UpdatedAt,
                    payment.DeletedAt,
                    payment.LastSyncedAt,
                    payment.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static Payment Create(CorePushSyncContext context, CorePushPaymentSyncEntity entity)
    {
        Payment payment = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(payment, entity, context, isUpdate: false);
        return payment;
    }

    private static void ApplyValues(Payment payment, CorePushPaymentSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        payment.CoreId = entity.CoreId;
        payment.ProviderId = entity.ProviderId;
        payment.PatientId = entity.PatientId;
        payment.TypeId = entity.TypeId;
        payment.MethodId = entity.MethodId;
        payment.CurrencyId = entity.CurrencyId;
        payment.Amount = entity.Amount;
        payment.Date = entity.Date;
        payment.Description = entity.Description;
        payment.IsActive = entity.IsActive;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(payment, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(payment);
    }

    private async Task EnsureMissingCurrenciesAsync(
        CorePushSyncContext context,
        IEnumerable<CorePushPaymentSyncEntity> entities,
        HashSet<string> validCurrencyIds,
        CancellationToken cancellationToken)
    {
        List<string> missingCurrencyIds = entities
            .Select(entity => entity.CurrencyId)
            .Where(currencyId => !string.IsNullOrWhiteSpace(currencyId) && !validCurrencyIds.Contains(currencyId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (missingCurrencyIds.Count == 0)
            return;

        foreach (string currencyId in missingCurrencyIds)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(currencyId, out string coreId))
                continue;

            _db.Currencies.Add(new Currency
            {
                Id = currencyId,
                CustomerId = context.CustomerId,
                CoreId = coreId,
                Symbol = coreId.Length <= 50 ? coreId : coreId[..50],
                CreatedAt = context.SyncTimestamp,
                LastSyncedAt = context.SyncTimestamp,
                LastModifiedAt = context.SyncTimestamp,
                CreatedByProviderId = SyncServerScope.ServerId
            });
            validCurrencyIds.Add(currencyId);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static bool TryOmitNegativeAmount(
        CorePushSyncContext context,
        CorePushPaymentSyncEntity entity,
        Dictionary<string, Payment> paymentsById)
    {
        if (entity.Operation == SyncEntityOperation.Deleted || entity.Amount >= 0)
            return false;

        if (paymentsById.TryGetValue(entity.Id, out Payment? existing))
        {
            CorePushAudit.StampDelete(existing, entity.DeletedAt, context);
            context.Results.AddDeleted();
            return true;
        }

        context.Results.AddWarning(new ResponseError
        {
            Code = "CORE_PUSH_PAYMENT_NEGATIVE_AMOUNT_SKIPPED",
            Message = $"Payment with core_id '{entity.CoreId}' has amount {entity.Amount}, which is below 0, so it was skipped."
        });
        return true;
    }

    private static bool TryValidateRequiredForeignKeys(
        CorePushSyncContext context,
        CorePushPaymentSyncEntity entity,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<string> validTypeIds,
        HashSet<string> validMethodIds,
        HashSet<string> validCurrencyIds)
    {
        if (!CorePushLookups.TryGetCanonicalId(validProviderIds, entity.ProviderId, out string _))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_PROVIDER_NOT_FOUND", "provider_id", entity.ProviderId);
            return false;
        }

        if (!validPatientIds.Contains(entity.PatientId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_PATIENT_NOT_FOUND", "patient_id", entity.PatientId.ToString());
            return false;
        }

        if (!CorePushLookups.TryGetCanonicalId(validTypeIds, entity.TypeId, out string _))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_TYPE_NOT_FOUND", "type_id", entity.TypeId);
            return false;
        }

        if (!CorePushLookups.TryGetCanonicalId(validMethodIds, entity.MethodId, out string _))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_METHOD_NOT_FOUND", "method_id", entity.MethodId);
            return false;
        }

        if (!CorePushLookups.TryGetCanonicalId(validCurrencyIds, entity.CurrencyId, out string _))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_CURRENCY_NOT_FOUND", "currency_id", entity.CurrencyId);
            return false;
        }

        return true;
    }

    private static void AddNotFound(CorePushSyncContext context, CorePushPaymentSyncEntity entity, string code, string fieldName, string value)
    {
        context.Results.AddWarning(new ResponseError
        {
            Code = code,
            Message = $"Payment with core_id '{entity.CoreId}' references {fieldName} '{value}' that does not exist, so it was skipped."
        });
    }
}
