using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Providers;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncProviderRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushProviderSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] providerIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        Guid[] personIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PersonId));

        var providersById = await CorePushLookups.LoadByStringId(
            _db.Providers,
            context.CustomerId,
            providerIds,
            cancellationToken);

        HashSet<Guid> validPersonIds = await CorePushLookups.LoadValidGuidIds(
            _db.Persons,
            context.CustomerId,
            personIds,
            cancellationToken);

        foreach (CorePushProviderSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted &&
                !validPersonIds.Contains(entity.PersonId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_PROVIDER_PERSON_NOT_FOUND",
                    Message = $"Provider with core_id '{entity.CoreId}' references person_id '{entity.PersonId}' that does not exist."
                });
                continue;
            }

            CorePushStringKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                providersById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context.SyncTimestamp),
                provider => _db.Add(provider),
                "Provider");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static Provider Create(CorePushSyncContext context, CorePushProviderSyncEntity entity)
    {
        Provider provider = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            LoginAttempts = 0,
            IsLocked = false,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(provider, entity, context, isUpdate: false);
        return provider;
    }

    private static void ApplyValues(Provider provider, CorePushProviderSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        provider.CoreId = entity.CoreId;
        provider.PersonId = entity.PersonId;
        provider.Username = entity.Username!;
        provider.Password = entity.Password!;
        provider.Color = entity.Color;
        provider.WorkingHoursStart = entity.WorkingHoursStart;
        provider.WorkingHoursEnd = entity.WorkingHoursEnd;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(provider, entity.UpdatedAt, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(provider);
    }
}
