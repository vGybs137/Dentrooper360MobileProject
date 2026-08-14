using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.PaymentMethods;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPaymentMethodRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPaymentMethodSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPaymentMethodSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] syncIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var paymentMethodsBySyncId = await _db.PaymentMethods
            .Where(paymentMethod =>
                paymentMethod.CustomerId == context.CustomerId &&
                syncIds.Contains(paymentMethod.Id))
            .ToDictionaryAsync(
                paymentMethod => paymentMethod.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (CorePushPaymentMethodSyncEntity entity in syncEntities)
        {
            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, paymentMethodsBySyncId);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, paymentMethodsBySyncId);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, paymentMethodsBySyncId);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushPaymentMethodSyncEntity entity, Dictionary<string, PaymentMethod> paymentMethodsBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (paymentMethodsBySyncId.TryGetValue(entity.Id, out var existingPaymentMethod))
        {
            ApplyValues(existingPaymentMethod, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Payment method", entity.Id);
            return;
        }

        PaymentMethod paymentMethod = Create(context, entity, coreId);
        context.Results.AddCreated();
        _db.Add(paymentMethod);
        paymentMethodsBySyncId.Add(entity.Id, paymentMethod);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushPaymentMethodSyncEntity entity, Dictionary<string, PaymentMethod> paymentMethodsBySyncId)
    {
        if (!CoreSyncIdHelper.TryGetCoreId(entity.Id, out string coreId))
            return;

        if (!paymentMethodsBySyncId.TryGetValue(entity.Id, out var existingPaymentMethod))
        {
            PaymentMethod paymentMethod = Create(context, entity, coreId);
            CorePushUpsertResults.DoesNotExistCreated(context, "Payment method", entity.Id);
            _db.Add(paymentMethod);
            paymentMethodsBySyncId.Add(entity.Id, paymentMethod);
            return;
        }

        ApplyValues(existingPaymentMethod, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushPaymentMethodSyncEntity entity, Dictionary<string, PaymentMethod> paymentMethodsBySyncId)
    {
        if (!paymentMethodsBySyncId.TryGetValue(entity.Id, out var paymentMethod))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Payment method", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(paymentMethod, context.SyncTimestamp);
        context.Results.AddDeleted();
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
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };
    }

    private static void ApplyValues(PaymentMethod paymentMethod, CorePushPaymentMethodSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        paymentMethod.NameEn = entity.NameEn!;
        paymentMethod.NameAr = entity.NameAr;
        paymentMethod.NameFr = entity.NameFr;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(paymentMethod, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(paymentMethod);
    }
}
