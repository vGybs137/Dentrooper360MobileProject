using Clinic.Contracts.Sync.Mobile.Push;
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

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push;

public sealed class MobilePushSyncProviderWorkingHoursRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushProviderWorkingHoursRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushProviderWorkingHoursRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        string[] ids = CollectIds(changes);
        Dictionary<string, ProviderWorkingHours> workingHoursById = await CorePushLookups.LoadByStringId(
            _db.ProviderWorkingHours,
            context.CustomerId,
            ids,
            cancellationToken);

        var liveRecords = changes
            .Where(change => change.Operation != SyncEntityOperation.Deleted)
            .Select(change => change.Record!)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.ProviderId));
        HashSet<string> validProviderIds = await CorePushLookups.LoadValidStringIds(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushProviderWorkingHoursRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(context, change.Record!, workingHoursById, validProviderIds);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(context, change.Record!, workingHoursById, validProviderIds);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, workingHoursById);
                    break;
            }
        }
    }

    private static string[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushProviderWorkingHoursRecord>> changes)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePushTableChange<MobilePushProviderWorkingHoursRecord> change in changes)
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
        MobilePushProviderWorkingHoursRecord record,
        Dictionary<string, ProviderWorkingHours> workingHoursById,
        HashSet<string> validProviderIds)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        string providerId = ResolveProviderId(record.ProviderId);
        if (!validProviderIds.Contains(providerId))
            throw new InvalidOperationException(
                $"Cannot create provider working hours '{record.Id}' because provider_id '{providerId}' was not found for this customer.");

        if (workingHoursById.TryGetValue(record.Id, out ProviderWorkingHours? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(
                existing,
                context,
                SyncTableNames.ProviderWorkingHours,
                record.Id);
            ApplyValues(existing, record, providerId);
            MobilePushAudit.StampUpdate(existing, context);
            MobilePushOutboxRecorder.Record(
                context,
                SyncEntityType.ProviderWorkingHours,
                existing.Id,
                SyncEntityOperation.Updated);
            return;
        }

        ProviderWorkingHours created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CoreId = ResolveCoreId(record.Id),
            ProviderId = providerId,
            DayOfWeek = ResolveDayOfWeek(record.DayOfWeek),
            StartHour = ResolveStartHour(record.StartHour),
            EndHour = ResolveEndHour(record.EndHour),
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        MobilePushAudit.StampCreate(created, context);
        MobilePushOutboxRecorder.Record(
            context,
            SyncEntityType.ProviderWorkingHours,
            created.Id,
            SyncEntityOperation.Created);
        workingHoursById[created.Id] = created;
        _db.ProviderWorkingHours.Add(created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushProviderWorkingHoursRecord record,
        Dictionary<string, ProviderWorkingHours> workingHoursById,
        HashSet<string> validProviderIds)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        string providerId = ResolveProviderId(record.ProviderId);
        if (!validProviderIds.Contains(providerId))
            throw new InvalidOperationException(
                $"Cannot update provider working hours '{record.Id}' because provider_id '{providerId}' was not found for this customer.");

        if (!workingHoursById.TryGetValue(record.Id, out ProviderWorkingHours? existing))
        {
            ApplyCreated(context, record, workingHoursById, validProviderIds);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.ProviderWorkingHours, record.Id);

        MobilePushConflictHelper.EnsureNotConflicted(
            existing,
            context,
            SyncTableNames.ProviderWorkingHours,
            record.Id);
        ApplyValues(existing, record, providerId);
        MobilePushAudit.StampUpdate(existing, context);
        MobilePushOutboxRecorder.Record(
            context,
            SyncEntityType.ProviderWorkingHours,
            existing.Id,
            SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<string, ProviderWorkingHours> workingHoursById)
    {
        if (!BelongsToCustomer(context, id))
            return;

        if (!workingHoursById.TryGetValue(id, out ProviderWorkingHours? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(
            existing,
            context,
            SyncTableNames.ProviderWorkingHours,
            id);
        MobilePushAudit.StampDelete(existing, context);
        MobilePushOutboxRecorder.Record(
            context,
            SyncEntityType.ProviderWorkingHours,
            existing.Id,
            SyncEntityOperation.Deleted);
    }

    private static bool BelongsToCustomer(MobilePushSyncContext context, string id) =>
        id.StartsWith($"{context.CustomerId}@", StringComparison.OrdinalIgnoreCase);

    private static string ResolveCoreId(string id) =>
        CoreSyncIdHelper.TryGetCoreId(id, out string coreId) ? coreId : id;

    private static string ResolveProviderId(string? providerId) =>
        string.IsNullOrWhiteSpace(providerId)
            ? throw new InvalidOperationException("provider_id is required for provider working hours.")
            : providerId;

    private static byte ResolveDayOfWeek(byte? dayOfWeek)
    {
        if (dayOfWeek is null or < 0 or > 6)
            throw new InvalidOperationException("day_of_week must be between 0 (Sunday) and 6 (Saturday).");

        return dayOfWeek.Value;
    }

    private static TimeOnly ResolveStartHour(TimeOnly? startHour) =>
        startHour ?? throw new InvalidOperationException("start_hour is required for provider working hours.");

    private static TimeOnly ResolveEndHour(TimeOnly? endHour) =>
        endHour ?? throw new InvalidOperationException("end_hour is required for provider working hours.");

    private static void ApplyValues(
        ProviderWorkingHours workingHours,
        MobilePushProviderWorkingHoursRecord record,
        string providerId)
    {
        workingHours.ProviderId = providerId;
        workingHours.DayOfWeek = ResolveDayOfWeek(record.DayOfWeek);
        workingHours.StartHour = ResolveStartHour(record.StartHour);
        workingHours.EndHour = ResolveEndHour(record.EndHour);
    }
}
