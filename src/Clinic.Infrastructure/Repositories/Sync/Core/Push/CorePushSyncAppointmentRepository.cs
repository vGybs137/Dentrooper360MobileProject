using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncAppointmentRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushAppointmentSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        Guid[] appointmentIds = [.. syncEntities.Select(entity => entity.Id).Distinct()];

        string[] providerIds = DistinctIds(syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .Select(entity => entity.ProviderId));

        Guid[] patientIds = [.. syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted && entity.PatientId is not null)
            .Select(entity => entity.PatientId!.Value)
            .Distinct()];

        string[] typeIds = DistinctIds(syncEntities.Select(entity => entity.TypeId));
        string[] locationIds = DistinctIds(syncEntities.Select(entity => entity.LocationId));

        var appointmentsById = await _db.Appointments
            .Where(appointment =>
                appointment.CustomerId == context.CustomerId &&
                appointmentIds.Contains(appointment.Id))
            .ToDictionaryAsync(appointment => appointment.Id, cancellationToken);

        HashSet<string> validProviderIds = await LoadValidProviderIds(context, providerIds, cancellationToken);
        HashSet<Guid> validPatientIds = await LoadValidPatientIds(context, patientIds, cancellationToken);
        HashSet<string> validTypeIds = await LoadValidAppointmentTypeIds(context, typeIds, cancellationToken);
        HashSet<string> validLocationIds = await LoadValidLocationIds(context, locationIds, cancellationToken);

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

                if (entity.PatientId is not null && !validPatientIds.Contains(entity.PatientId.Value))
                {
                    context.Results.AddWarning(new ResponseError
                    {
                        Code = "CORE_PUSH_APPOINTMENT_PATIENT_NOT_FOUND",
                        Message = $"Appointment with mobile_id '{entity.Id}' references patient_id '{entity.PatientId}' that does not exist, so patient_id was left empty."
                    });
                    entity.PatientId = null;
                }

                if (entity.TypeId is not null && !validTypeIds.Contains(entity.TypeId))
                {
                    context.Results.AddWarning(new ResponseError
                    {
                        Code = "CORE_PUSH_APPOINTMENT_TYPE_NOT_FOUND",
                        Message = $"Appointment with mobile_id '{entity.Id}' references type_id '{entity.TypeId}' that does not exist, so type_id was left empty."
                    });
                    entity.TypeId = null;
                }

                if (entity.LocationId is not null && !validLocationIds.Contains(entity.LocationId))
                {
                    context.Results.AddWarning(new ResponseError
                    {
                        Code = "CORE_PUSH_APPOINTMENT_LOCATION_NOT_FOUND",
                        Message = $"Appointment with mobile_id '{entity.Id}' references location_id '{entity.LocationId}' that does not exist, so location_id was left empty."
                    });
                    entity.LocationId = null;
                }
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Appointment create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Appointment update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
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
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Appointment delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        appointment.DeletedAt = context.SyncTimestamp;
        appointment.DeletedByProviderId = SyncServerScope.ServerId;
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
        appointment.DeletedAt = null;
        appointment.DeletedByProviderId = null;

        if (isUpdate)
        {
            appointment.UpdatedAt = context.SyncTimestamp;
            appointment.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }

    private async Task<HashSet<string>> LoadValidProviderIds(CorePushSyncContext context, string[] providerIds, CancellationToken cancellationToken)
    {
        if (providerIds.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.Providers
            .Where(provider =>
                provider.CustomerId == context.CustomerId &&
                provider.DeletedAt == null &&
                providerIds.Contains(provider.Id))
            .Select(provider => provider.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<Guid>> LoadValidPatientIds(CorePushSyncContext context, Guid[] patientIds, CancellationToken cancellationToken)
    {
        if (patientIds.Length == 0)
            return [];

        return (await _db.Patients
            .Where(patient =>
                patient.CustomerId == context.CustomerId &&
                patient.DeletedAt == null &&
                patientIds.Contains(patient.Id))
            .Select(patient => patient.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet();
    }

    private async Task<HashSet<string>> LoadValidAppointmentTypeIds(CorePushSyncContext context, string[] typeIds, CancellationToken cancellationToken)
    {
        if (typeIds.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.AppointmentTypes
            .Where(type =>
                type.CustomerId == context.CustomerId &&
                type.DeletedAt == null &&
                typeIds.Contains(type.Id))
            .Select(type => type.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<string>> LoadValidLocationIds(CorePushSyncContext context, string[] locationIds, CancellationToken cancellationToken)
    {
        if (locationIds.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await _db.Locations
            .Where(location =>
                location.CustomerId == context.CustomerId &&
                location.DeletedAt == null &&
                locationIds.Contains(location.Id))
            .Select(location => location.Id)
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
