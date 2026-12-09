using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Appointments;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncAppointmentRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushAppointmentSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushAppointmentSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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
                if (!CorePushLookups.TryGetCanonicalId(validProviderIds, entity.ProviderId, out string _))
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

            CorePushGuidKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                appointmentsById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                appointment => _db.Add(appointment),
                "Appointment");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushAppointmentSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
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

        Dictionary<string, Appointment> appointmentsByCoreId = await LoadByCoreIdAsync(
            context,
            syncEntities,
            cancellationToken);
        foreach (Appointment match in appointmentsByCoreId.Values)
            appointmentsById.TryAdd(match.Id, match);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Appointment> rows = new(syncEntities.Count);
        HashSet<Guid> queued = [];

        foreach (CorePushAppointmentSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (!CorePushLookups.TryGetCanonicalId(validProviderIds, entity.ProviderId, out string canonicalProviderId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_APPOINTMENT_PROVIDER_NOT_FOUND",
                    Message = $"Appointment with mobile_id '{entity.Id}' references provider_id '{entity.ProviderId}' that does not exist."
                });
                continue;
            }

            entity.ProviderId = canonicalProviderId;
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

            if (!appointmentsById.TryGetValue(entity.Id, out Appointment? existing)
                && !string.IsNullOrWhiteSpace(entity.CoreId))
            {
                appointmentsByCoreId.TryGetValue(entity.CoreId, out existing);
            }

            if (existing is not null)
            {
                if (!queued.Add(existing.Id))
                    continue;

                ApplyValues(existing, entity, context, isUpdate: true);
                appointmentsById[existing.Id] = existing;
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            if (!queued.Add(entity.Id))
                continue;

            Appointment created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            appointmentsById[entity.Id] = created;
            if (!string.IsNullOrWhiteSpace(created.CoreId))
                appointmentsByCoreId[created.CoreId] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "appointments",
            CoreFirstSyncBulkColumns.Appointments,
            rows,
            appointment =>
            [
                appointment.Id,
                appointment.CoreId,
                appointment.CustomerId,
                appointment.ProviderId,
                appointment.PatientId,
                appointment.TypeId,
                appointment.LocationId,
                appointment.Subject,
                appointment.Status,
                appointment.Description,
                appointment.StartTime,
                appointment.EndTime,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    appointment.CreatedByProviderId!,
                    appointment.UpdatedByProviderId,
                    appointment.DeletedByProviderId,
                    appointment.CreatedAt,
                    appointment.UpdatedAt,
                    appointment.DeletedAt,
                    appointment.LastSyncedAt,
                    appointment.LastModifiedAt)
            ],
            cancellationToken);
    }

    private async Task<Dictionary<string, Appointment>> LoadByCoreIdAsync(
        CorePushSyncContext context,
        List<CorePushAppointmentSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        Dictionary<string, Appointment> byCoreId = new(StringComparer.OrdinalIgnoreCase);
        string[] coreIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.CoreId));
        if (coreIds.Length == 0)
            return byCoreId;

        List<Appointment> matches = await _db.Appointments
            .Where(appointment =>
                appointment.CustomerId == context.CustomerId &&
                appointment.CoreId != null &&
                coreIds.Contains(appointment.CoreId))
            .ToListAsync(cancellationToken);

        foreach (Appointment match in matches)
        {
            if (match.CoreId is not null)
                byCoreId.TryAdd(match.CoreId, match);
        }

        return byCoreId;
    }

    private static string? Limit(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            return value;

        return value[..maxLength];
    }

    private static Appointment Create(CorePushSyncContext context, CorePushAppointmentSyncEntity entity)
    {
        Appointment appointment = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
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
        appointment.Subject = Limit(entity.Subject, 250) ?? string.Empty;
        appointment.Status = Limit(entity.Status, 50) ?? "New";
        appointment.Description = Limit(entity.Description, 150);
        appointment.StartTime = entity.StartTime;
        appointment.EndTime = entity.EndTime;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(appointment, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(appointment);
    }
}
