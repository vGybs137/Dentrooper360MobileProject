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

public sealed class MobilePushSyncRecallRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushRecallRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushRecallRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        string[] ids = CollectIds(changes);
        Dictionary<string, Recall> recallsById = await CorePushLookups.LoadByStringId(
            _db.Recalls,
            context.CustomerId,
            ids,
            cancellationToken);

        var liveRecords = changes
            .Where(change => change.Operation != SyncEntityOperation.Deleted)
            .Select(change => change.Record!)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.PatientId));
        Guid[] appointmentIds = CorePushLookups.DistinctIds(
            liveRecords
                .Where(record => record.AppointmentId.HasValue)
                .Select(record => record.AppointmentId!.Value));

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
        HashSet<Guid> validAppointmentIds = await CorePushLookups.LoadValidGuidIds(
            _db.Appointments,
            context.CustomerId,
            appointmentIds,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushRecallRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(
                        context,
                        change.Record!,
                        recallsById,
                        validProviderIds,
                        validPatientIds,
                        validAppointmentIds);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(
                        context,
                        change.Record!,
                        recallsById,
                        validProviderIds,
                        validPatientIds,
                        validAppointmentIds);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, recallsById);
                    break;
            }
        }
    }

    private static string[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushRecallRecord>> changes)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePushTableChange<MobilePushRecallRecord> change in changes)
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
        MobilePushRecallRecord record,
        Dictionary<string, Recall> recallsById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<Guid> validAppointmentIds)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (!validProviderIds.Contains(record.ProviderId) ||
            !validPatientIds.Contains(record.PatientId) ||
            (record.AppointmentId is Guid appointmentId && !validAppointmentIds.Contains(appointmentId)))
            return;

        if (recallsById.TryGetValue(record.Id, out Recall? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Recalls, record.Id);
            ApplyValues(existing, record);
            MobilePushAudit.StampUpdate(existing, context);
            MobilePushOutboxRecorder.Record(context, SyncEntityType.Recall, existing.Id, SyncEntityOperation.Updated);
            return;
        }

        Recall created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CoreId = ResolveCoreId(record.Id),
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        ApplyValues(created, record);
        MobilePushAudit.StampCreate(created, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Recall, created.Id, SyncEntityOperation.Created);
        recallsById[created.Id] = created;
        _db.Recalls.Add(created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushRecallRecord record,
        Dictionary<string, Recall> recallsById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<Guid> validAppointmentIds)
    {
        if (!BelongsToCustomer(context, record.Id))
            return;

        if (!validProviderIds.Contains(record.ProviderId) ||
            !validPatientIds.Contains(record.PatientId) ||
            (record.AppointmentId is Guid appointmentId && !validAppointmentIds.Contains(appointmentId)))
            return;

        if (!recallsById.TryGetValue(record.Id, out Recall? existing))
        {
            ApplyCreated(context, record, recallsById, validProviderIds, validPatientIds, validAppointmentIds);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.Recalls, record.Id);

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Recalls, record.Id);
        ApplyValues(existing, record);
        MobilePushAudit.StampUpdate(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Recall, existing.Id, SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<string, Recall> recallsById)
    {
        if (!BelongsToCustomer(context, id))
            return;

        if (!recallsById.TryGetValue(id, out Recall? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Recalls, id);
        MobilePushAudit.StampDelete(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Recall, existing.Id, SyncEntityOperation.Deleted);
    }

    private static bool BelongsToCustomer(MobilePushSyncContext context, string id) =>
        id.StartsWith($"{context.CustomerId}@", StringComparison.OrdinalIgnoreCase);

    private static string ResolveCoreId(string id) =>
        CoreSyncIdHelper.TryGetCoreId(id, out string coreId) ? coreId : id;

    private static void ApplyValues(Recall recall, MobilePushRecallRecord record)
    {
        recall.ProviderId = record.ProviderId;
        recall.PatientId = record.PatientId;
        recall.AppointmentId = record.AppointmentId;
        recall.ServiceCode = record.ServiceCode;
        recall.ServiceNameEn = StringNormalizer.CapitalizeOptional(record.ServiceNameEn) ?? "Untitled";
        recall.ServiceNameAr = StringNormalizer.CapitalizeOptional(record.ServiceNameAr);
        recall.ServiceNameFr = StringNormalizer.CapitalizeOptional(record.ServiceNameFr);
        recall.Interval = record.Interval;
        recall.ReminderInterval = record.ReminderInterval;
        recall.Date = record.Date;
        recall.DueDate = record.DueDate;
        recall.Note = record.Note;
        recall.IsActive = record.IsActive;
    }
}
