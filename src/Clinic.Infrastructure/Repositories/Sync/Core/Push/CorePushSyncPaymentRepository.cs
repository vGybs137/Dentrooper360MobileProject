using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Payments;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] paymentIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var liveEntities = syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .ToList();

        string[] providerIds = DistinctIds(liveEntities.Select(entity => entity.ProviderId));
        Guid[] patientIds = [.. liveEntities.Select(entity => entity.PatientId).Distinct()];
        string[] typeIds = DistinctIds(liveEntities.Select(entity => entity.TypeId));
        string[] methodIds = DistinctIds(liveEntities.Select(entity => entity.MethodId));
        string[] currencyIds = DistinctIds(liveEntities.Select(entity => entity.CurrencyId));
        string[] statusIds = DistinctIds(liveEntities.Select(entity => entity.StatusId));

        var paymentsById = await _db.Payments
            .Where(payment =>
                payment.CustomerId == context.CustomerId &&
                paymentIds.Contains(payment.Id))
            .ToDictionaryAsync(
                payment => payment.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        HashSet<string> validProviderIds = await LoadValidProviderIds(context, providerIds, cancellationToken);
        HashSet<Guid> validPatientIds = await LoadValidPatientIds(context, patientIds, cancellationToken);
        HashSet<string> validTypeIds = await LoadValidPaymentTypeIds(context, typeIds, cancellationToken);
        HashSet<string> validMethodIds = await LoadValidPaymentMethodIds(context, methodIds, cancellationToken);
        HashSet<string> validCurrencyIds = await LoadValidCurrencyIds(context, currencyIds, cancellationToken);
        HashSet<string> validStatusIds = await LoadValidPaymentStatusIds(context, statusIds, cancellationToken);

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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Payment create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Payment update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Payment delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        payment.DeletedAt = context.SyncTimestamp;
        payment.DeletedByProviderId = SyncServerScope.ServerId;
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
        payment.DeletedAt = null;
        payment.DeletedByProviderId = null;

        if (isUpdate)
        {
            payment.UpdatedAt = context.SyncTimestamp;
            payment.UpdatedByProviderId = SyncServerScope.ServerId;
        }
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

    private async Task<HashSet<string>> LoadValidProviderIds(CorePushSyncContext context, string[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.Providers
            .Where(provider =>
                provider.CustomerId == context.CustomerId &&
                provider.DeletedAt == null &&
                ids.Contains(provider.Id))
            .Select(provider => provider.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<Guid>> LoadValidPatientIds(CorePushSyncContext context, Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
            return [];

        return (await _db.Patients
            .Where(patient =>
                patient.CustomerId == context.CustomerId &&
                patient.DeletedAt == null &&
                ids.Contains(patient.Id))
            .Select(patient => patient.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet();
    }

    private async Task<HashSet<string>> LoadValidPaymentTypeIds(CorePushSyncContext context, string[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.PaymentTypes
            .Where(type =>
                type.CustomerId == context.CustomerId &&
                type.DeletedAt == null &&
                ids.Contains(type.Id))
            .Select(type => type.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<string>> LoadValidPaymentMethodIds(CorePushSyncContext context, string[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.PaymentMethods
            .Where(method =>
                method.CustomerId == context.CustomerId &&
                method.DeletedAt == null &&
                ids.Contains(method.Id))
            .Select(method => method.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<string>> LoadValidCurrencyIds(CorePushSyncContext context, string[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.Currencies
            .Where(currency =>
                currency.CustomerId == context.CustomerId &&
                currency.DeletedAt == null &&
                ids.Contains(currency.Id))
            .Select(currency => currency.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<string>> LoadValidPaymentStatusIds(CorePushSyncContext context, string[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.PaymentStatuses
            .Where(status =>
                status.CustomerId == context.CustomerId &&
                status.DeletedAt == null &&
                ids.Contains(status.Id))
            .Select(status => status.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static string[] DistinctIds(IEnumerable<string?> ids)
    {
        return [.. ids
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }
}
