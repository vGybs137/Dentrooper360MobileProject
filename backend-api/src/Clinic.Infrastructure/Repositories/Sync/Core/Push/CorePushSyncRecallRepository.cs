using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Recalls;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncRecallRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushRecallSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushRecallSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] recallIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PatientId));
        Guid[] appointmentIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted && entity.AppointmentId.HasValue)
                .Select(entity => entity.AppointmentId!.Value));

        var recallsById = await CorePushLookups.LoadByStringId(
            _db.Recalls,
            context.CustomerId,
            recallIds,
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
        HashSet<Guid> validAppointmentIds = await CorePushLookups.LoadValidGuidIds(
            _db.Appointments,
            context.CustomerId,
            appointmentIds,
            cancellationToken);

        foreach (CorePushRecallSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (!CorePushLookups.TryGetCanonicalId(validProviderIds, entity.ProviderId, out string _))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_RECALL_PROVIDER_NOT_FOUND",
                        Message = $"Recall with core_id '{entity.CoreId}' references provider_id '{entity.ProviderId}' that does not exist."
                    });
                    continue;
                }

                if (!validPatientIds.Contains(entity.PatientId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_RECALL_PATIENT_NOT_FOUND",
                        Message = $"Recall with core_id '{entity.CoreId}' references patient_id '{entity.PatientId}' that does not exist."
                    });
                    continue;
                }

                if (entity.AppointmentId is Guid appointmentId && !validAppointmentIds.Contains(appointmentId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_RECALL_APPOINTMENT_NOT_FOUND",
                        Message = $"Recall with core_id '{entity.CoreId}' references appointment_id '{appointmentId}' that does not exist."
                    });
                    continue;
                }
            }

            CorePushStringKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                recallsById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                recall => _db.Add(recall),
                "Recall");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushRecallSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] recallIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PatientId));
        Guid[] appointmentIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted && entity.AppointmentId.HasValue)
                .Select(entity => entity.AppointmentId!.Value));

        var recallsById = await CorePushLookups.LoadByStringId(
            _db.Recalls,
            context.CustomerId,
            recallIds,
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
        HashSet<Guid> validAppointmentIds = await CorePushLookups.LoadValidGuidIds(
            _db.Appointments,
            context.CustomerId,
            appointmentIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Recall> rows = new(syncEntities.Count);

        foreach (CorePushRecallSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (!CorePushLookups.TryGetCanonicalId(validProviderIds, entity.ProviderId, out string _))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_RECALL_PROVIDER_NOT_FOUND",
                    Message = $"Recall with core_id '{entity.CoreId}' references provider_id '{entity.ProviderId}' that does not exist."
                });
                continue;
            }

            if (!validPatientIds.Contains(entity.PatientId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_RECALL_PATIENT_NOT_FOUND",
                    Message = $"Recall with core_id '{entity.CoreId}' references patient_id '{entity.PatientId}' that does not exist."
                });
                continue;
            }

            if (entity.AppointmentId is Guid appointmentId && !validAppointmentIds.Contains(appointmentId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_RECALL_APPOINTMENT_NOT_FOUND",
                    Message = $"Recall with core_id '{entity.CoreId}' references appointment_id '{appointmentId}' that does not exist."
                });
                continue;
            }

            if (recallsById.TryGetValue(entity.Id, out Recall? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Recall created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            recallsById[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "recalls",
            CoreFirstSyncBulkColumns.Recalls,
            rows,
            recall =>
            [
                recall.Id,
                recall.CoreId,
                recall.CustomerId,
                recall.ProviderId,
                recall.PatientId,
                recall.AppointmentId,
                recall.ServiceCode,
                recall.ServiceNameEn,
                recall.ServiceNameAr,
                recall.ServiceNameFr,
                recall.Interval,
                recall.ReminderInterval,
                recall.Date,
                recall.DueDate,
                recall.Note,
                recall.IsActive,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    recall.CreatedByProviderId,
                    recall.UpdatedByProviderId,
                    recall.DeletedByProviderId,
                    recall.CreatedAt,
                    recall.UpdatedAt,
                    recall.DeletedAt,
                    recall.LastSyncedAt,
                    recall.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static Recall Create(CorePushSyncContext context, CorePushRecallSyncEntity entity)
    {
        Recall recall = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(recall, entity, context, isUpdate: false);
        return recall;
    }

    private static void ApplyValues(Recall recall, CorePushRecallSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        recall.CoreId = entity.CoreId;
        recall.ProviderId = entity.ProviderId;
        recall.PatientId = entity.PatientId;
        recall.AppointmentId = entity.AppointmentId;
        recall.ServiceCode = entity.ServiceCode;
        recall.ServiceNameEn = entity.ServiceNameEn;
        recall.ServiceNameAr = entity.ServiceNameAr;
        recall.ServiceNameFr = entity.ServiceNameFr;
        recall.Interval = entity.Interval;
        recall.ReminderInterval = entity.ReminderInterval;
        recall.Date = entity.Date;
        recall.DueDate = entity.DueDate;
        recall.Note = entity.Note;
        recall.IsActive = entity.IsActive;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(recall, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(recall);
    }
}
