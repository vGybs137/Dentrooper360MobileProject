using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.AppointmentTypes;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncAppointmentTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushAppointmentTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushAppointmentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var appointmentTypesBySyncId = await _db.AppointmentTypes
            .Where(appointmentType =>
                appointmentType.CustomerId == context.CustomerId &&
                syncIds.Contains(appointmentType.Id))
            .ToDictionaryAsync(
                appointmentType => appointmentType.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushAppointmentTypeSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, appointmentTypesBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, appointmentTypesBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, appointmentTypesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushAppointmentTypeSyncEntity entity, Dictionary<string, AppointmentType> appointmentTypesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (appointmentTypesBySyncId.TryGetValue(entity.Id, out var existingAppointmentType))
        {
            ApplyValues(existingAppointmentType, entity, context, isUpdate: true);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Appointment type create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
            return;
        }

        AppointmentType appointmentType = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(appointmentType);
        appointmentTypesBySyncId.Add(entity.Id, appointmentType);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushAppointmentTypeSyncEntity entity, Dictionary<string, AppointmentType> appointmentTypesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!appointmentTypesBySyncId.TryGetValue(entity.Id, out var existingAppointmentType))
        {
            AppointmentType appointmentType = Create(context, entity, coreId);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Appointment type update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
            _db.Add(appointmentType);
            appointmentTypesBySyncId.Add(entity.Id, appointmentType);
            return;
        }

        ApplyValues(existingAppointmentType, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushAppointmentTypeSyncEntity entity, Dictionary<string, AppointmentType> appointmentTypesBySyncId)
    {
        if (!appointmentTypesBySyncId.TryGetValue(entity.Id, out var appointmentType))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Appointment type delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        appointmentType.DeletedAt = context.SyncTimestamp;
        appointmentType.DeletedByProviderId = SyncServerScope.ServerId;
        context.Results.AddDeleted();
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
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(AppointmentType appointmentType, CorePushAppointmentTypeSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        appointmentType.NameEn = entity.NameEn!;
        appointmentType.NameAr = entity.NameAr;
        appointmentType.NameFr = entity.NameFr;
        appointmentType.Color = entity.Color;
        appointmentType.DeletedAt = null;
        appointmentType.DeletedByProviderId = null;

        if (isUpdate)
        {
            appointmentType.UpdatedAt = context.SyncTimestamp;
            appointmentType.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }
}
