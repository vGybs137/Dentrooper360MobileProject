using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.AppointmentTypes;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncAppointmentTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushAppointmentTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushAppointmentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var appointmentTypesBySyncId = await CorePushLookups.LoadByStringId(
            _db.AppointmentTypes,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushAppointmentTypeSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                appointmentTypesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                appointmentType => _db.Add(appointmentType),
                "Appointment type");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushAppointmentTypeSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var appointmentTypesBySyncId = await CorePushLookups.LoadByStringId(
            _db.AppointmentTypes,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<AppointmentType> rows = new(syncEntities.Count);

        foreach (CorePushAppointmentTypeSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (appointmentTypesBySyncId.TryGetValue(entity.Id, out AppointmentType? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            AppointmentType created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            appointmentTypesBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "appointment_types",
            CoreFirstSyncBulkColumns.AppointmentTypes,
            rows,
            appointmentType =>
            [
                appointmentType.Id,
                appointmentType.CoreId,
                appointmentType.CustomerId,
                appointmentType.NameEn,
                appointmentType.NameAr,
                appointmentType.NameFr,
                appointmentType.Color,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    appointmentType.CreatedByProviderId,
                    appointmentType.UpdatedByProviderId,
                    appointmentType.DeletedByProviderId,
                    appointmentType.CreatedAt,
                    appointmentType.UpdatedAt,
                    appointmentType.DeletedAt,
                    appointmentType.LastSyncedAt,
                    appointmentType.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static AppointmentType Create(CorePushSyncContext context, CorePushAppointmentTypeSyncEntity entity, string coreId)
    {
        return new AppointmentType
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            NameEn = entity.NameEn!,
            NameAr = entity.NameAr,
            NameFr = entity.NameFr,
            Color = entity.Color,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(AppointmentType appointmentType, CorePushAppointmentTypeSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        appointmentType.NameEn = entity.NameEn!;
        appointmentType.NameAr = entity.NameAr;
        appointmentType.NameFr = entity.NameFr;
        appointmentType.Color = entity.Color;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(appointmentType, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(appointmentType);
    }
}
