using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Application.Normalization;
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

public sealed class MobilePushSyncServiceRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushServiceRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushServiceRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        string[] ids = CollectIds(changes);
        Dictionary<string, Service> servicesById = await CorePushLookups.LoadByStringId(
            _db.Services,
            context.CustomerId,
            ids,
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
        IReadOnlyDictionary<string, string> statusIdsByName = await MobilePushLookupResolver.LoadServiceStatusIdsByNameEn(
            _db,
            context.CustomerId,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushServiceRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(context, change.Record!, servicesById, validProviderIds, validPatientIds, statusIdsByName);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(context, change.Record!, servicesById, validProviderIds, validPatientIds, statusIdsByName);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, servicesById);
                    break;
            }
        }
    }

    private static string[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushServiceRecord>> changes)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePushTableChange<MobilePushServiceRecord> change in changes)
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
        MobilePushServiceRecord record,
        Dictionary<string, Service> servicesById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        IReadOnlyDictionary<string, string> statusIdsByName)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        string? statusId = MobilePushLookupResolver.ResolveId(statusIdsByName, record.Status);
        if (statusId is null ||
            !validProviderIds.Contains(record.ProviderId) ||
            !validPatientIds.Contains(record.PatientId))
        {
            return;
        }

        if (servicesById.TryGetValue(record.Id, out Service? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Services, record.Id);
            ApplyValues(existing, record, statusId);
            MobilePushAudit.StampUpdate(existing, context);
            MobilePushOutboxRecorder.Record(context, SyncEntityType.Service, existing.Id, SyncEntityOperation.Updated);
            return;
        }

        Service created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CoreId = ResolveCoreId(record.Id),
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        ApplyValues(created, record, statusId);
        MobilePushAudit.StampCreate(created, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Service, created.Id, SyncEntityOperation.Created);
        servicesById[created.Id] = created;
        _db.Services.Add(created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushServiceRecord record,
        Dictionary<string, Service> servicesById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        IReadOnlyDictionary<string, string> statusIdsByName)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        string? statusId = MobilePushLookupResolver.ResolveId(statusIdsByName, record.Status);
        if (statusId is null ||
            !validProviderIds.Contains(record.ProviderId) ||
            !validPatientIds.Contains(record.PatientId))
        {
            return;
        }

        if (!servicesById.TryGetValue(record.Id, out Service? existing))
        {
            ApplyCreated(context, record, servicesById, validProviderIds, validPatientIds, statusIdsByName);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.Services, record.Id);

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Services, record.Id);
        ApplyValues(existing, record, statusId);
        MobilePushAudit.StampUpdate(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Service, existing.Id, SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<string, Service> servicesById)
    {
        if (!BelongsToCustomer(context, id))
            return;

        if (!servicesById.TryGetValue(id, out Service? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Services, id);
        MobilePushAudit.StampDelete(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Service, existing.Id, SyncEntityOperation.Deleted);
    }

    private static bool BelongsToCustomer(MobilePushSyncContext context, string id) =>
        id.StartsWith($"{context.CustomerId}@", StringComparison.OrdinalIgnoreCase);

    private static string ResolveCoreId(string id) =>
        CoreSyncIdHelper.TryGetCoreId(id, out string coreId) ? coreId : id;

    private static void ApplyValues(Service service, MobilePushServiceRecord record, string statusId)
    {
        service.ProviderId = record.ProviderId;
        service.PatientId = record.PatientId;
        service.StatusId = statusId;
        service.Code = record.Code;
        service.NameEn = StringNormalizer.CapitalizeOptional(record.NameEn) ?? "Untitled";
        service.NameAr = StringNormalizer.CapitalizeOptional(record.NameAr);
        service.NameFr = StringNormalizer.CapitalizeOptional(record.NameFr);
        service.Date = record.Date;
        service.Note = record.Note;
        service.Fee = record.Fee;
        service.Color = ColorHelper.FromHex(record.Color);
        service.PostedDate = record.PostedDate;
        service.IsPosted = record.IsPosted;
    }
}
