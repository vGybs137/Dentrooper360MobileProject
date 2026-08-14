using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.PaymentStatuses;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentStatusRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentStatusSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var paymentStatusesBySyncId = await _db.PaymentStatuses
            .Where(paymentStatus =>
                paymentStatus.CustomerId == context.CustomerId &&
                syncIds.Contains(paymentStatus.Id))
            .ToDictionaryAsync(
                paymentStatus => paymentStatus.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushPaymentStatusSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, paymentStatusesBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, paymentStatusesBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, paymentStatusesBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushPaymentStatusSyncEntity entity, Dictionary<string, PaymentStatus> paymentStatusesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (paymentStatusesBySyncId.TryGetValue(entity.Id, out var existingPaymentStatus))
        {
            ApplyValues(existingPaymentStatus, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Payment status", entity.Id);
            return;
        }

        PaymentStatus paymentStatus = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(paymentStatus);
        paymentStatusesBySyncId.Add(entity.Id, paymentStatus);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushPaymentStatusSyncEntity entity, Dictionary<string, PaymentStatus> paymentStatusesBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!paymentStatusesBySyncId.TryGetValue(entity.Id, out var existingPaymentStatus))
        {
            PaymentStatus paymentStatus = Create(context, entity, coreId);
            CorePushUpsertResults.DoesNotExistCreated(context, "Payment status", entity.Id);
            _db.Add(paymentStatus);
            paymentStatusesBySyncId.Add(entity.Id, paymentStatus);
            return;
        }

        ApplyValues(existingPaymentStatus, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushPaymentStatusSyncEntity entity, Dictionary<string, PaymentStatus> paymentStatusesBySyncId)
    {
        if (!paymentStatusesBySyncId.TryGetValue(entity.Id, out var paymentStatus))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Payment status", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(paymentStatus, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static PaymentStatus Create(CorePushSyncContext context, CorePushPaymentStatusSyncEntity entity, string coreId)
    {
        return new PaymentStatus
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

    private static void ApplyValues(PaymentStatus paymentStatus, CorePushPaymentStatusSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        paymentStatus.NameEn = entity.NameEn!;
        paymentStatus.NameAr = entity.NameAr;
        paymentStatus.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(paymentStatus, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(paymentStatus);
    }
}
