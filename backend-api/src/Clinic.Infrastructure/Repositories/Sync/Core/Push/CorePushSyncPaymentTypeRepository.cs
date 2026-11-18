using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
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

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                paymentType => _db.Add(paymentType),
                "Payment type");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushPaymentTypeSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var paymentTypesBySyncId = await CorePushLookups.LoadByStringId(
            _db.PaymentTypes,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<PaymentType> rows = new(syncEntities.Count);

        foreach (CorePushPaymentTypeSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (paymentTypesBySyncId.TryGetValue(entity.Id, out PaymentType? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            PaymentType created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            paymentTypesBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "payment_types",
            CoreFirstSyncBulkColumns.PaymentTypes,
            rows,
            paymentType =>
            [
                paymentType.Id,
                paymentType.CoreId,
                paymentType.CustomerId,
                paymentType.NameEn,
                paymentType.NameAr,
                paymentType.NameFr,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    paymentType.CreatedByProviderId,
                    paymentType.UpdatedByProviderId,
                    paymentType.DeletedByProviderId,
                    paymentType.CreatedAt,
                    paymentType.UpdatedAt,
                    paymentType.DeletedAt,
                    paymentType.LastSyncedAt,
                    paymentType.LastModifiedAt)
            ],
            cancellationToken);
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
            CorePushAudit.RestoreAndStampUpdate(paymentType, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(paymentType);
    }
}
