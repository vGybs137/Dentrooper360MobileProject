using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Helpers;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push;

public sealed class MobilePushSyncPaymentRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushPaymentRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushPaymentRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        string[] ids = CollectIds(changes);
        Dictionary<string, Payment> paymentsById = await CorePushLookups.LoadByStringId(
            _db.Payments,
            context.CustomerId,
            ids,
            cancellationToken);

        IReadOnlyDictionary<string, string> typeIdsByName = await MobilePushLookupResolver.LoadPaymentTypeIdsByNameEn(
            _db,
            context.CustomerId,
            cancellationToken);
        IReadOnlyDictionary<string, string> methodIdsByName = await MobilePushLookupResolver.LoadPaymentMethodIdsByNameEn(
            _db,
            context.CustomerId,
            cancellationToken);
        IReadOnlyDictionary<string, string> currencyIdsBySymbol = await MobilePushLookupResolver.LoadCurrencyIdsBySymbol(
            _db,
            context.CustomerId,
            cancellationToken);
        IReadOnlyDictionary<string, string> statusIdsByName = await MobilePushLookupResolver.LoadPaymentStatusIdsByNameEn(
            _db,
            context.CustomerId,
            cancellationToken);

        var liveRecords = changes
            .Where(change => change.Operation != SyncEntityOperation.Deleted)
            .Select(change => change.Record!)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.PatientId));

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

        foreach (MobilePushTableChange<MobilePushPaymentRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(
                        context,
                        change.Record!,
                        paymentsById,
                        validProviderIds,
                        validPatientIds,
                        typeIdsByName,
                        methodIdsByName,
                        currencyIdsBySymbol,
                        statusIdsByName);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(
                        context,
                        change.Record!,
                        paymentsById,
                        validProviderIds,
                        validPatientIds,
                        typeIdsByName,
                        methodIdsByName,
                        currencyIdsBySymbol,
                        statusIdsByName);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, paymentsById);
                    break;
            }
        }
    }

    private static string[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushPaymentRecord>> changes)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePushTableChange<MobilePushPaymentRecord> change in changes)
        {
            if (change.Operation == SyncEntityOperation.Deleted)
            {
                if (!string.IsNullOrWhiteSpace(change.DeletedId))
                    ids.Add(change.DeletedId);
                continue;
            }

            if (!string.IsNullOrWhiteSpace(change.Record?.Id))
                ids.Add(change.Record.Id);
        }

        return [.. ids];
    }

    private void ApplyCreated(
        MobilePushSyncContext context,
        MobilePushPaymentRecord record,
        Dictionary<string, Payment> paymentsById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        IReadOnlyDictionary<string, string> typeIdsByName,
        IReadOnlyDictionary<string, string> methodIdsByName,
        IReadOnlyDictionary<string, string> currencyIdsBySymbol,
        IReadOnlyDictionary<string, string> statusIdsByName)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (!TryResolveForeignKeys(
                record,
                validProviderIds,
                validPatientIds,
                typeIdsByName,
                methodIdsByName,
                currencyIdsBySymbol,
                statusIdsByName,
                out string typeId,
                out string methodId,
                out string currencyId,
                out string statusId))
        {
            return;
        }

        if (paymentsById.TryGetValue(record.Id, out Payment? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Payments, record.Id);
            ApplyValues(existing, record, typeId, methodId, currencyId, statusId);
            MobilePushAudit.StampUpdate(existing, context);
            return;
        }

        Payment created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CoreId = ResolveCoreId(record.Id),
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(created, record, typeId, methodId, currencyId, statusId);
        MobilePushAudit.StampCreate(created, context);
        paymentsById[created.Id] = created;
        _db.Payments.Add(created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushPaymentRecord record,
        Dictionary<string, Payment> paymentsById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        IReadOnlyDictionary<string, string> typeIdsByName,
        IReadOnlyDictionary<string, string> methodIdsByName,
        IReadOnlyDictionary<string, string> currencyIdsBySymbol,
        IReadOnlyDictionary<string, string> statusIdsByName)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (!TryResolveForeignKeys(
                record,
                validProviderIds,
                validPatientIds,
                typeIdsByName,
                methodIdsByName,
                currencyIdsBySymbol,
                statusIdsByName,
                out string typeId,
                out string methodId,
                out string currencyId,
                out string statusId))
        {
            return;
        }

        if (!paymentsById.TryGetValue(record.Id, out Payment? existing))
        {
            ApplyCreated(
                context,
                record,
                paymentsById,
                validProviderIds,
                validPatientIds,
                typeIdsByName,
                methodIdsByName,
                currencyIdsBySymbol,
                statusIdsByName);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.Payments, record.Id);

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Payments, record.Id);
        ApplyValues(existing, record, typeId, methodId, currencyId, statusId);
        MobilePushAudit.StampUpdate(existing, context);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<string, Payment> paymentsById)
    {
        if (!BelongsToCustomer(context, id))
            return;

        if (!paymentsById.TryGetValue(id, out Payment? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Payments, id);
        MobilePushAudit.StampDelete(existing, context);
    }

    private static bool TryResolveForeignKeys(
        MobilePushPaymentRecord record,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        IReadOnlyDictionary<string, string> typeIdsByName,
        IReadOnlyDictionary<string, string> methodIdsByName,
        IReadOnlyDictionary<string, string> currencyIdsBySymbol,
        IReadOnlyDictionary<string, string> statusIdsByName,
        out string typeId,
        out string methodId,
        out string currencyId,
        out string statusId)
    {
        typeId = MobilePushLookupResolver.ResolveId(typeIdsByName, record.Type) ?? string.Empty;
        methodId = MobilePushLookupResolver.ResolveId(methodIdsByName, record.Method) ?? string.Empty;
        currencyId = MobilePushLookupResolver.ResolveId(currencyIdsBySymbol, record.Currency) ?? string.Empty;
        statusId = MobilePushLookupResolver.ResolveId(statusIdsByName, record.Status) ?? string.Empty;

        return validProviderIds.Contains(record.ProviderId) &&
               validPatientIds.Contains(record.PatientId) &&
               !string.IsNullOrEmpty(typeId) &&
               !string.IsNullOrEmpty(methodId) &&
               !string.IsNullOrEmpty(currencyId) &&
               !string.IsNullOrEmpty(statusId);
    }

    private static bool BelongsToCustomer(MobilePushSyncContext context, string id) =>
        id.StartsWith($"{context.CustomerId}@", StringComparison.OrdinalIgnoreCase);

    private static string ResolveCoreId(string id) =>
        CoreSyncIdHelper.TryGetCoreId(id, out string coreId) ? coreId : id;

    private static void ApplyValues(
        Payment payment,
        MobilePushPaymentRecord record,
        string typeId,
        string methodId,
        string currencyId,
        string statusId)
    {
        payment.ProviderId = record.ProviderId;
        payment.PatientId = record.PatientId;
        payment.TypeId = typeId;
        payment.MethodId = methodId;
        payment.CurrencyId = currencyId;
        payment.StatusId = statusId;
        payment.Amount = record.Amount;
        payment.Date = record.Date;
        payment.PostedDate = record.PostedDate;
        payment.Description = record.Description;
        payment.IsPosted = record.IsPosted;
        payment.IsActive = record.IsActive;
    }
}
