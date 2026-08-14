using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.PaymentStatuses;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentStatusRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentStatusSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentStatusSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var paymentStatusesBySyncId = await CorePushLookups.LoadByStringId(
            _db.PaymentStatuses,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushPaymentStatusSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                paymentStatusesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                paymentStatus => _db.Add(paymentStatus),
                "Payment status");
        }

        await _db.SaveChangesAsync(cancellationToken);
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
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(PaymentStatus paymentStatus, CorePushPaymentStatusSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        paymentStatus.NameEn = entity.NameEn!;
        paymentStatus.NameAr = entity.NameAr;
        paymentStatus.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(paymentStatus, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(paymentStatus);
    }
}
