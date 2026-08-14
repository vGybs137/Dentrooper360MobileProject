using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Payments;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] paymentIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));

        var liveEntities = syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.PatientId));
        string[] typeIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.TypeId));
        string[] methodIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.MethodId));
        string[] currencyIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.CurrencyId));
        string[] statusIds = CorePushLookups.DistinctIds(liveEntities.Select(entity => entity.StatusId));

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
        HashSet<string> validStatusIds = await CorePushLookups.LoadValidStringIds(
            _db.PaymentStatuses,
            context.CustomerId,
            statusIds,
            cancellationToken);

        foreach (CorePushPaymentSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted &&
                !TryValidateRequiredForeignKeys(
                    context,
                    entity,
                    validProviderIds,
                    validPatientIds,
                    validTypeIds,
                    validMethodIds,
                    validCurrencyIds,
                    validStatusIds))
            {
                continue;
            }

            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, paymentsById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, paymentsById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, paymentsById);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushPaymentSyncEntity entity, Dictionary<string, Payment> paymentsById)
    {
        if (paymentsById.TryGetValue(entity.Id, out var existingPayment))
        {
            ApplyValues(existingPayment, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Payment", entity.Id);
            return;
        }

        Payment payment = Create(context, entity);
        context.Results.AddCreated();
        _db.Add(payment);
        paymentsById.Add(entity.Id, payment);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushPaymentSyncEntity entity, Dictionary<string, Payment> paymentsById)
    {
        if (!paymentsById.TryGetValue(entity.Id, out var existingPayment))
        {
            Payment payment = Create(context, entity);
            CorePushUpsertResults.DoesNotExistCreated(context, "Payment", entity.Id);
            _db.Add(payment);
            paymentsById.Add(entity.Id, payment);
            return;
        }

        ApplyValues(existingPayment, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushPaymentSyncEntity entity, Dictionary<string, Payment> paymentsById)
    {
        if (!paymentsById.TryGetValue(entity.Id, out var payment))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Payment", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(payment, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static Payment Create(CorePushSyncContext context, CorePushPaymentSyncEntity entity)
    {
        Payment payment = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = context.SyncTimestamp,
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
        payment.StatusId = entity.StatusId;
        payment.Amount = entity.Amount;
        payment.Date = entity.Date;
        payment.PostedDate = entity.PostedDate;
        payment.Description = entity.Description;
        payment.IsPosted = entity.IsPosted;
        payment.IsActive = entity.IsActive;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(payment, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(payment);
    }

    private static bool TryValidateRequiredForeignKeys(
        CorePushSyncContext context,
        CorePushPaymentSyncEntity entity,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<string> validTypeIds,
        HashSet<string> validMethodIds,
        HashSet<string> validCurrencyIds,
        HashSet<string> validStatusIds)
    {
        if (!validProviderIds.Contains(entity.ProviderId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_PROVIDER_NOT_FOUND", "provider_id", entity.ProviderId);
            return false;
        }

        if (!validPatientIds.Contains(entity.PatientId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_PATIENT_NOT_FOUND", "patient_id", entity.PatientId.ToString());
            return false;
        }

        if (!validTypeIds.Contains(entity.TypeId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_TYPE_NOT_FOUND", "type_id", entity.TypeId);
            return false;
        }

        if (!validMethodIds.Contains(entity.MethodId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_METHOD_NOT_FOUND", "method_id", entity.MethodId);
            return false;
        }

        if (!validCurrencyIds.Contains(entity.CurrencyId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_CURRENCY_NOT_FOUND", "currency_id", entity.CurrencyId);
            return false;
        }

        if (!validStatusIds.Contains(entity.StatusId))
        {
            AddNotFound(context, entity, "CORE_PUSH_PAYMENT_STATUS_NOT_FOUND", "status_id", entity.StatusId);
            return false;
        }

        return true;
    }

    private static void AddNotFound(CorePushSyncContext context, CorePushPaymentSyncEntity entity, string code, string fieldName, string value)
    {
        context.Results.AddError(new ResponseError
        {
            Code = code,
            Message = $"Payment with core_id '{entity.CoreId}' references {fieldName} '{value}' that does not exist."
        });
    }
}
