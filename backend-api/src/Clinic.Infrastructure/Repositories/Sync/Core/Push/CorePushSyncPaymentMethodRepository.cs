using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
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

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                paymentMethod => _db.Add(paymentMethod),
                "Payment method");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushPaymentMethodSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        string[] syncIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var paymentMethodsBySyncId = await CorePushLookups.LoadByStringId(
            _db.PaymentMethods,
            context.CustomerId,
            syncIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<PaymentMethod> rows = new(syncEntities.Count);

        foreach (CorePushPaymentMethodSyncEntity entity in syncEntities)
        {
            if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string? coreId) || coreId is null)
                continue;

            if (paymentMethodsBySyncId.TryGetValue(entity.Id, out PaymentMethod? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            PaymentMethod created = Create(context, entity, coreId);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            paymentMethodsBySyncId[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "payment_methods",
            CoreFirstSyncBulkColumns.PaymentMethods,
            rows,
            paymentMethod =>
            [
                paymentMethod.Id,
                paymentMethod.CoreId,
                paymentMethod.CustomerId,
                paymentMethod.NameEn,
                paymentMethod.NameAr,
                paymentMethod.NameFr,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    paymentMethod.CreatedByProviderId,
                    paymentMethod.UpdatedByProviderId,
                    paymentMethod.DeletedByProviderId,
                    paymentMethod.CreatedAt,
                    paymentMethod.UpdatedAt,
                    paymentMethod.DeletedAt,
                    paymentMethod.LastSyncedAt,
                    paymentMethod.LastModifiedAt)
            ],
            cancellationToken);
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
            CorePushAudit.RestoreAndStampUpdate(paymentMethod, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(paymentMethod);
    }
}
