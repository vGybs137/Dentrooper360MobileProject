using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Appointments;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncAppointmentRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushAppointmentSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        Guid[] appointmentIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PatientId));
        string[] typeIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.TypeId));
        string[] locationIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.LocationId));

        var appointmentsById = await CorePushLookups.LoadByGuidId(
            _db.Appointments,
            context.CustomerId,
            appointmentIds,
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
            _db.AppointmentTypes,
            context.CustomerId,
            typeIds,
            cancellationToken);
        HashSet<string> validLocationIds = await CorePushLookups.LoadValidStringIds(
            _db.Locations,
            context.CustomerId,
            locationIds,
            cancellationToken);

        foreach (CorePushAppointmentSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (!validProviderIds.Contains(entity.ProviderId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_APPOINTMENT_PROVIDER_NOT_FOUND",
                        Message = $"Appointment with mobile_id '{entity.Id}' references provider_id '{entity.ProviderId}' that does not exist."
                    });
                    continue;
                }

                entity.PatientId = CorePushLookups.ClearMissingOptional(
                    context,
                    entity.PatientId,
                    validPatientIds,
                    "CORE_PUSH_APPOINTMENT_PATIENT_NOT_FOUND",
                    $"Appointment with mobile_id '{entity.Id}' references patient_id '{entity.PatientId}' that does not exist, so patient_id was left empty.");

                entity.TypeId = CorePushLookups.ClearMissingOptional(
                    context,
                    entity.TypeId,
                    validTypeIds,
                    "CORE_PUSH_APPOINTMENT_TYPE_NOT_FOUND",
                    $"Appointment with mobile_id '{entity.Id}' references type_id '{entity.TypeId}' that does not exist, so type_id was left empty.");

                entity.LocationId = CorePushLookups.ClearMissingOptional(
                    context,
                    entity.LocationId,
                    validLocationIds,
                    "CORE_PUSH_APPOINTMENT_LOCATION_NOT_FOUND",
                    $"Appointment with mobile_id '{entity.Id}' references location_id '{entity.LocationId}' that does not exist, so location_id was left empty.");
            }

            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, appointmentsById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, appointmentsById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, appointmentsById);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushAppointmentSyncEntity entity, Dictionary<Guid, Appointment> appointmentsById)
    {
        if (appointmentsById.TryGetValue(entity.Id, out var existingAppointment))
        {
            ApplyValues(existingAppointment, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Appointment", entity.Id);
            return;
        }

        Appointment appointment = Create(context, entity);
        context.Results.AddCreated();
        _db.Add(appointment);
        appointmentsById.Add(entity.Id, appointment);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushAppointmentSyncEntity entity, Dictionary<Guid, Appointment> appointmentsById)
    {
        if (!appointmentsById.TryGetValue(entity.Id, out var existingAppointment))
        {
            Appointment appointment = Create(context, entity);
            CorePushUpsertResults.DoesNotExistCreated(context, "Appointment", entity.Id);
            _db.Add(appointment);
            appointmentsById.Add(entity.Id, appointment);
            return;
        }

        ApplyValues(existingAppointment, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushAppointmentSyncEntity entity, Dictionary<Guid, Appointment> appointmentsById)
    {
        if (!appointmentsById.TryGetValue(entity.Id, out var appointment))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Appointment", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(appointment, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static Appointment Create(CorePushSyncContext context, CorePushAppointmentSyncEntity entity)
    {
        Appointment appointment = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(appointment, entity, context, isUpdate: false);
        return appointment;
    }

    private static void ApplyValues(Appointment appointment, CorePushAppointmentSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        appointment.CoreId = entity.CoreId;
        appointment.ProviderId = entity.ProviderId;
        appointment.PatientId = entity.PatientId;
        appointment.TypeId = entity.TypeId;
        appointment.LocationId = entity.LocationId;
        appointment.Subject = entity.Subject;
        appointment.Status = entity.Status;
        appointment.Description = entity.Description;
        appointment.StartTime = entity.StartTime;
        appointment.EndTime = entity.EndTime;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(appointment, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(appointment);
    }
}
