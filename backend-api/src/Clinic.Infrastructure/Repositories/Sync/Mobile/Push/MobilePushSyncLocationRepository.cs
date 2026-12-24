using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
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

public sealed class MobilePushSyncLocationRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushLocationRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushLocationRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        string[] ids = CollectIds(changes);
        Dictionary<string, Location> locationsById = await CorePushLookups.LoadByStringId(
            _db.Locations,
            context.CustomerId,
            ids,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushLocationRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(context, change.Record!, locationsById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(context, change.Record!, locationsById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, locationsById);
                    break;
            }
        }
    }

    private static string[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushLocationRecord>> changes)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePushTableChange<MobilePushLocationRecord> change in changes)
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
        MobilePushLocationRecord record,
        Dictionary<string, Location> locationsById)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (locationsById.TryGetValue(record.Id, out Location? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Locations, record.Id);
            ApplyValues(existing, record);
            MobilePushAudit.StampUpdate(existing, context);
            MobilePushOutboxRecorder.Record(context, SyncEntityType.Location, existing.Id, SyncEntityOperation.Updated);
            return;
        }

        Location created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CoreId = ResolveCoreId(record.Id),
            NameEn = ResolveNameEn(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        MobilePushAudit.StampCreate(created, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Location, created.Id, SyncEntityOperation.Created);
        locationsById[created.Id] = created;
        _db.Locations.Add(created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushLocationRecord record,
        Dictionary<string, Location> locationsById)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (!locationsById.TryGetValue(record.Id, out Location? existing))
        {
            ApplyCreated(context, record, locationsById);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.Locations, record.Id);

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Locations, record.Id);
        ApplyValues(existing, record);
        MobilePushAudit.StampUpdate(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Location, existing.Id, SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<string, Location> locationsById)
    {
        if (!BelongsToCustomer(context, id))
            return;

        if (!locationsById.TryGetValue(id, out Location? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Locations, id);
        MobilePushAudit.StampDelete(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Location, existing.Id, SyncEntityOperation.Deleted);
    }

    private static bool BelongsToCustomer(MobilePushSyncContext context, string id) =>
        id.StartsWith($"{context.CustomerId}@", StringComparison.OrdinalIgnoreCase);

    private static string ResolveCoreId(string id) =>
        CoreSyncIdHelper.TryGetCoreId(id, out string coreId) ? coreId : id;

    private static string ResolveNameEn(string? nameEn) =>
        StringNormalizer.CapitalizeOptional(nameEn) ?? "Untitled";

    private static void ApplyValues(Location location, MobilePushLocationRecord record)
    {
        location.NameEn = ResolveNameEn(record.NameEn);
        location.NameAr = StringNormalizer.CapitalizeOptional(record.NameAr);
        location.NameFr = StringNormalizer.CapitalizeOptional(record.NameFr);
    }
}
