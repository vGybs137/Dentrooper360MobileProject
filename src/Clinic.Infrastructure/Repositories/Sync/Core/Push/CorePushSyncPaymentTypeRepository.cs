using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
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
            CorePushUpsertResults.AlreadyExists(context, "Payment type", entity.Id);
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
            CorePushUpsertResults.DoesNotExistCreated(context, "Payment type", entity.Id);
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
            CorePushUpsertResults.DoesNotExistSkipped(context, "Payment type", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(paymentType, context.SyncTimestamp);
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
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(paymentType, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(paymentType);
    }
}
