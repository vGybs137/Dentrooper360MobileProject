using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Helpers;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push;

public sealed class MobilePushSyncAppointmentRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushAppointmentRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushAppointmentRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        Guid[] ids = CollectIds(changes);
        Dictionary<Guid, Appointment> appointmentsById = await CorePushLookups.LoadByGuidId(
            _db.Appointments,
            context.CustomerId,
            ids,
            cancellationToken);

        var liveRecords = changes
            .Where(change => change.Operation != SyncEntityOperation.Deleted)
            .Select(change => change.Record!)
            .ToList();

        string[] providerIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.PatientId));
        string[] typeIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.TypeId));
        string[] locationIds = CorePushLookups.DistinctIds(liveRecords.Select(record => record.LocationId));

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
            _db.AppointmentTypes,
            context.CustomerId,
            typeIds,
            cancellationToken);
        HashSet<string> validLocationIds = await CorePushLookups.LoadValidStringIds(
            _db.Locations,
            context.CustomerId,
            locationIds,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushAppointmentRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(context, change.Record!, appointmentsById, validProviderIds, validPatientIds, validTypeIds, validLocationIds);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(context, change.Record!, appointmentsById, validProviderIds, validPatientIds, validTypeIds, validLocationIds);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, appointmentsById);
                    break;
            }
        }
    }

    private static Guid[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushAppointmentRecord>> changes)
    {
        HashSet<Guid> ids = [];

        foreach (MobilePushTableChange<MobilePushAppointmentRecord> change in changes)
        {
            if (change.Operation == SyncEntityOperation.Deleted)
            {
                if (Guid.TryParse(change.DeletedId, out Guid deletedId))
                    ids.Add(deletedId);
                continue;
            }

            ids.Add(change.Record!.Id);
        }

        return [.. ids];
    }

    private void ApplyCreated(
        MobilePushSyncContext context,
        MobilePushAppointmentRecord record,
        Dictionary<Guid, Appointment> appointmentsById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<string> validTypeIds,
        HashSet<string> validLocationIds)
    {
        if (!validProviderIds.Contains(record.ProviderId))
            throw new InvalidOperationException(
                $"Cannot create appointment '{record.Id}' because provider_id '{record.ProviderId}' was not found for this customer.");

        if (appointmentsById.TryGetValue(record.Id, out Appointment? existing))
        {
            MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Appointments, record.Id.ToString());
            ApplyValues(existing, record, validProviderIds, validPatientIds, validTypeIds, validLocationIds);
            MobilePushAudit.StampUpdate(existing, context);
            MobilePushOutboxRecorder.Record(context, SyncEntityType.Appointment, existing.Id, SyncEntityOperation.Updated);
            return;
        }

        Appointment created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        ApplyValues(created, record, validProviderIds, validPatientIds, validTypeIds, validLocationIds);
        MobilePushAudit.StampCreate(created, context);
        appointmentsById[created.Id] = created;
        _db.Appointments.Add(created);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Appointment, created.Id, SyncEntityOperation.Created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushAppointmentRecord record,
        Dictionary<Guid, Appointment> appointmentsById,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<string> validTypeIds,
        HashSet<string> validLocationIds)
    {
        if (!validProviderIds.Contains(record.ProviderId))
            throw new InvalidOperationException(
                $"Cannot update appointment '{record.Id}' because provider_id '{record.ProviderId}' was not found for this customer.");

        if (!appointmentsById.TryGetValue(record.Id, out Appointment? existing))
        {
            ApplyCreated(context, record, appointmentsById, validProviderIds, validPatientIds, validTypeIds, validLocationIds);
            return;
        }

        if (existing.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.Appointments, record.Id.ToString());

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Appointments, record.Id.ToString());
        ApplyValues(existing, record, validProviderIds, validPatientIds, validTypeIds, validLocationIds);
        MobilePushAudit.StampUpdate(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Appointment, existing.Id, SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<Guid, Appointment> appointmentsById)
    {
        if (!Guid.TryParse(id, out Guid appointmentId))
            return;

        if (!appointmentsById.TryGetValue(appointmentId, out Appointment? existing))
            return;

        if (existing.DeletedAt is not null)
            return;

        MobilePushConflictHelper.EnsureNotConflicted(existing, context, SyncTableNames.Appointments, id);
        existing.Status = "Deleted";
        MobilePushAudit.StampDelete(existing, context);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Appointment, existing.Id, SyncEntityOperation.Deleted);
    }

    private static void ApplyValues(
        Appointment appointment,
        MobilePushAppointmentRecord record,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<string> validTypeIds,
        HashSet<string> validLocationIds)
    {
        appointment.ProviderId = validProviderIds.Contains(record.ProviderId) ? record.ProviderId : appointment.ProviderId;
        appointment.PatientId = record.PatientId is not null && validPatientIds.Contains(record.PatientId.Value)
            ? record.PatientId
            : null;
        appointment.TypeId = record.TypeId is not null && validTypeIds.Contains(record.TypeId)
            ? record.TypeId
            : null;
        appointment.LocationId = record.LocationId is not null && validLocationIds.Contains(record.LocationId)
            ? record.LocationId
            : null;
        appointment.Subject = ResolveSubject(record.Subject);
        appointment.Status = StringNormalizer.NormalizeOptional(record.Status) ?? "New";
        appointment.Description = record.Description;
        appointment.StartTime = record.StartTime;
        appointment.EndTime = record.EndTime;
    }

    private static string ResolveSubject(string? subject) =>
        StringNormalizer.CapitalizeOptional(subject) ?? "Untitled";
}
