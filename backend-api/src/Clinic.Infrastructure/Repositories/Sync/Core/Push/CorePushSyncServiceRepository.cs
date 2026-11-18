using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Services;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncServiceRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushServiceSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushServiceSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        string[] serviceIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PatientId));
        string[] statusIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.StatusId));

        var servicesById = await CorePushLookups.LoadByStringId(
            _db.Services,
            context.CustomerId,
            serviceIds,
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
        HashSet<string> validStatusIds = await CorePushLookups.LoadValidStringIds(
            _db.ServiceStatuses,
            context.CustomerId,
            statusIds,
            cancellationToken);

        foreach (CorePushServiceSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted &&
                !TryValidateRequiredForeignKeys(context, entity, validProviderIds, validPatientIds, validStatusIds))
            {
                continue;
            }

            CorePushStringKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                servicesById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                service => _db.Add(service),
                "Service");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushServiceSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] serviceIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        string[] providerIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.ProviderId));
        Guid[] patientIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PatientId));
        string[] statusIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.StatusId));

        var servicesById = await CorePushLookups.LoadByStringId(
            _db.Services,
            context.CustomerId,
            serviceIds,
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
        HashSet<string> validStatusIds = await CorePushLookups.LoadValidStringIds(
            _db.ServiceStatuses,
            context.CustomerId,
            statusIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Service> rows = new(syncEntities.Count);

        foreach (CorePushServiceSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (!TryValidateRequiredForeignKeys(context, entity, validProviderIds, validPatientIds, validStatusIds))
                continue;

            if (servicesById.TryGetValue(entity.Id, out Service? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Service created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            servicesById[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "services",
            CoreFirstSyncBulkColumns.Services,
            rows,
            service =>
            [
                service.Id,
                service.CoreId,
                service.CustomerId,
                service.ProviderId,
                service.PatientId,
                service.StatusId,
                service.Code,
                service.NameEn,
                service.NameAr,
                service.NameFr,
                service.Date,
                service.Note,
                service.Fee,
                service.Color,
                service.PostedDate,
                service.IsPosted,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    service.CreatedByProviderId,
                    service.UpdatedByProviderId,
                    service.DeletedByProviderId,
                    service.CreatedAt,
                    service.UpdatedAt,
                    service.DeletedAt,
                    service.LastSyncedAt,
                    service.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static Service Create(CorePushSyncContext context, CorePushServiceSyncEntity entity)
    {
        Service service = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(service, entity, context, isUpdate: false);
        return service;
    }

    private static void ApplyValues(Service service, CorePushServiceSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        service.CoreId = entity.CoreId;
        service.ProviderId = entity.ProviderId;
        service.PatientId = entity.PatientId;
        service.StatusId = entity.StatusId;
        service.Code = entity.Code;
        service.NameEn = entity.NameEn;
        service.NameAr = entity.NameAr;
        service.NameFr = entity.NameFr;
        service.Date = entity.Date;
        service.Note = entity.Note;
        service.Fee = entity.Fee;
        service.Color = entity.Color;
        service.PostedDate = entity.PostedDate;
        service.IsPosted = entity.IsPosted;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(service, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(service);
    }

    private static bool TryValidateRequiredForeignKeys(
        CorePushSyncContext context,
        CorePushServiceSyncEntity entity,
        HashSet<string> validProviderIds,
        HashSet<Guid> validPatientIds,
        HashSet<string> validStatusIds)
    {
        if (!validProviderIds.Contains(entity.ProviderId))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "CORE_PUSH_SERVICE_PROVIDER_NOT_FOUND",
                Message = $"Service with core_id '{entity.CoreId}' references provider_id '{entity.ProviderId}' that does not exist."
            });
            return false;
        }

        if (!validPatientIds.Contains(entity.PatientId))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "CORE_PUSH_SERVICE_PATIENT_NOT_FOUND",
                Message = $"Service with core_id '{entity.CoreId}' references patient_id '{entity.PatientId}' that does not exist."
            });
            return false;
        }

        if (!validStatusIds.Contains(entity.StatusId))
        {
            context.Results.AddError(new ResponseError
            {
                Code = "CORE_PUSH_SERVICE_STATUS_NOT_FOUND",
                Message = $"Service with core_id '{entity.CoreId}' references status_id '{entity.StatusId}' that does not exist."
            });
            return false;
        }

        return true;
    }
}
