using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.PaymentTypes;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentTypeRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentTypeSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentTypeSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var paymentTypesBySyncId = await CorePushLookups.LoadByStringId(
            _db.PaymentTypes,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushPaymentTypeSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                paymentTypesBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                paymentType => _db.Add(paymentType),
                "Payment type");
        }

        await _db.SaveChangesAsync(cancellationToken);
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
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(PaymentType paymentType, CorePushPaymentTypeSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        paymentType.NameEn = entity.NameEn!;
        paymentType.NameAr = entity.NameAr;
        paymentType.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(paymentType, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(paymentType);
    }
}
