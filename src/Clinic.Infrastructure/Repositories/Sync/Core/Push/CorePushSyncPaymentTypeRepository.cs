using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.PaymentTypes;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var paymentTypesBySyncId = await _db.PaymentTypes
            .Where(paymentType =>
                paymentType.CustomerId == context.CustomerId &&
                syncIds.Contains(paymentType.Id))
            .ToDictionaryAsync(
                paymentType => paymentType.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushPaymentTypeSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, paymentTypesBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, paymentTypesBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, paymentTypesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushPaymentTypeSyncEntity entity, Dictionary<string, PaymentType> paymentTypesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (paymentTypesBySyncId.TryGetValue(entity.Id, out var existingPaymentType))
        {
            ApplyValues(existingPaymentType, entity, context, isUpdate: true);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Payment type create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
            return;
        }

        PaymentType paymentType = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(paymentType);
        paymentTypesBySyncId.Add(entity.Id, paymentType);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushPaymentTypeSyncEntity entity, Dictionary<string, PaymentType> paymentTypesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!paymentTypesBySyncId.TryGetValue(entity.Id, out var existingPaymentType))
        {
            PaymentType paymentType = Create(context, entity, coreId);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Payment type update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
            _db.Add(paymentType);
            paymentTypesBySyncId.Add(entity.Id, paymentType);
            return;
        }

        ApplyValues(existingPaymentType, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushPaymentTypeSyncEntity entity, Dictionary<string, PaymentType> paymentTypesBySyncId)
    {
        if (!paymentTypesBySyncId.TryGetValue(entity.Id, out var paymentType))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Payment type delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        paymentType.DeletedAt = context.SyncTimestamp;
        paymentType.DeletedByProviderId = SyncServerScope.ServerId;
        context.Results.AddDeleted();
    }

    private static PaymentType Create(CorePushSyncContext context, CorePushPaymentTypeSyncEntity entity, string coreId)
    {
        return new PaymentType
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CoreId = coreId,
            NameEn = entity.NameEn!,
            NameAr = entity.NameAr,
            NameFr = entity.NameFr,
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(PaymentType paymentType, CorePushPaymentTypeSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        paymentType.NameEn = entity.NameEn!;
        paymentType.NameAr = entity.NameAr;
        paymentType.NameFr = entity.NameFr;
        paymentType.DeletedAt = null;
        paymentType.DeletedByProviderId = null;

        if (isUpdate)
        {
            paymentType.UpdatedAt = context.SyncTimestamp;
            paymentType.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }
}
