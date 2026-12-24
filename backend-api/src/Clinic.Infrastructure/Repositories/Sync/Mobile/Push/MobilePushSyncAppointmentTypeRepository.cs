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

public sealed class MobilePushSyncAppointmentTypeRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushAppointmentTypeRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushAppointmentTypeRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        string[] ids = CollectIds(changes);
        Dictionary<string, AppointmentType> typesById = await CorePushLookups.LoadByStringId(
            _db.AppointmentTypes,
            context.CustomerId,
            ids,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushAppointmentTypeRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(context, change.Record!, typesById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(context, change.Record!, typesById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, typesById);
                    break;
            }
        }
    }

    private static string[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushAppointmentTypeRecord>> changes)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePushTableChange<MobilePushAppointmentTypeRecord> change in changes)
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
        MobilePushAppointmentTypeRecord record,
        Dictionary<string, AppointmentType> typesById)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (typesById.TryGetValue(record.Id, out AppointmentType? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.AppointmentTypes, record.Id);
            ApplyValues(existing, record);
            MobilePushAudit.StampUpdate(existing, context);
            MobilePushOutboxRecorder.Record(context, SyncEntityType.AppointmentType, existing.Id, SyncEntityOperation.Updated);
            return;
        }

        AppointmentType created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CoreId = ResolveCoreId(record.Id),
            NameEn = ResolveNameEn(record.NameEn),
            NameAr = StringNormalizer.CapitalizeOptional(record.NameAr),
            NameFr = StringNormalizer.CapitalizeOptional(record.NameFr),
            Color = ColorHelper.FromHex(record.Color),
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        MobilePushAudit.StampCreate(created, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.AppointmentType, created.Id, SyncEntityOperation.Created);
        typesById[created.Id] = created;
        _db.AppointmentTypes.Add(created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushAppointmentTypeRecord record,
        Dictionary<string, AppointmentType> typesById)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (!typesById.TryGetValue(record.Id, out AppointmentType? existing))
        {
            ApplyCreated(context, record, typesById);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.AppointmentTypes, record.Id);

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.AppointmentTypes, record.Id);
        ApplyValues(existing, record);
        MobilePushAudit.StampUpdate(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.AppointmentType, existing.Id, SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<string, AppointmentType> typesById)
    {
        if (!BelongsToCustomer(context, id))
            return;

        if (!typesById.TryGetValue(id, out AppointmentType? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.AppointmentTypes, id);
        MobilePushAudit.StampDelete(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.AppointmentType, existing.Id, SyncEntityOperation.Deleted);
    }

    private static bool BelongsToCustomer(MobilePushSyncContext context, string id) =>
        id.StartsWith($"{context.CustomerId}@", StringComparison.OrdinalIgnoreCase);

    private static string ResolveCoreId(string id) =>
        CoreSyncIdHelper.TryGetCoreId(id, out string coreId) ? coreId : id;

    private static string ResolveNameEn(string? nameEn) =>
        StringNormalizer.CapitalizeOptional(nameEn) ?? "Untitled";

    private static void ApplyValues(AppointmentType type, MobilePushAppointmentTypeRecord record)
    {
        type.NameEn = ResolveNameEn(record.NameEn);
        type.NameAr = StringNormalizer.CapitalizeOptional(record.NameAr);
        type.NameFr = StringNormalizer.CapitalizeOptional(record.NameFr);
        type.Color = ColorHelper.FromHex(record.Color);
    }
}
