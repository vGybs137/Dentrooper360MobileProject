using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.PaymentMethods;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentMethodRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentMethodSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentMethodSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var paymentMethodsBySyncId = await CorePushLookups.LoadByStringId(
            _db.PaymentMethods,
            context.CustomerId,
            syncIds,
            cancellationToken);

        foreach (CorePushPaymentMethodSyncEntity entity in syncEntities)
        {
            CorePushStringKeyUpsert.ApplyRequiringCoreId(
                context,
                entity.Operation,
                entity.Id,
                paymentMethodsBySyncId,
                coreId => Create(context, entity, coreId),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                paymentMethod => _db.Add(paymentMethod),
                "Payment method");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static PaymentMethod Create(CorePushSyncContext context, CorePushPaymentMethodSyncEntity entity, string coreId)
    {
        return new PaymentMethod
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

    private static void ApplyValues(PaymentMethod paymentMethod, CorePushPaymentMethodSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        paymentMethod.NameEn = entity.NameEn!;
        paymentMethod.NameAr = entity.NameAr;
        paymentMethod.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(paymentMethod, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(paymentMethod);
    }
}
