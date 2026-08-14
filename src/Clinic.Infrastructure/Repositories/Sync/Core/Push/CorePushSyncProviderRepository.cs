using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Providers;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncProviderRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushProviderSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] providerIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        Guid[] personIds = [.. syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .Select(entity => entity.PersonId)
            .Distinct()];

        var providersById = await _db.Providers
            .Where(provider =>
                provider.CustomerId == context.CustomerId &&
                providerIds.Contains(provider.Id))
            .ToDictionaryAsync(
                provider => provider.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        HashSet<Guid> validPersonIds = personIds.Length == 0
            ? []
            : (await _db.Persons
                .Where(person =>
                    person.CustomerId == context.CustomerId &&
                    person.DeletedAt == null &&
                    personIds.Contains(person.Id))
                .Select(person => person.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet();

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

            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, providersById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, providersById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, providersById);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushProviderSyncEntity entity, Dictionary<string, Provider> providersById)
    {
        if (providersById.TryGetValue(entity.Id, out var existingProvider))
        {
            ApplyValues(existingProvider, entity, context, isUpdate: true);
            CorePushUpsertResults.AlreadyExists(context, "Provider", entity.Id);
            return;
        }

        Provider provider = Create(context, entity);
        context.Results.AddCreated();
        _db.Add(provider);
        providersById.Add(entity.Id, provider);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushProviderSyncEntity entity, Dictionary<string, Provider> providersById)
    {
        if (!providersById.TryGetValue(entity.Id, out var existingProvider))
        {
            Provider provider = Create(context, entity);
            CorePushUpsertResults.DoesNotExistCreated(context, "Provider", entity.Id);
            _db.Add(provider);
            providersById.Add(entity.Id, provider);
            return;
        }

        ApplyValues(existingProvider, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushProviderSyncEntity entity, Dictionary<string, Provider> providersById)
    {
        if (!providersById.TryGetValue(entity.Id, out var provider))
        {
            CorePushUpsertResults.DoesNotExistSkipped(context, "Provider", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(provider, context.SyncTimestamp);
        context.Results.AddDeleted();
    }

    private static Provider Create(CorePushSyncContext context, CorePushProviderSyncEntity entity)
    {
        Provider provider = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            LoginAttempts = 0,
            IsLocked = false,
            CreatedAt = context.SyncTimestamp,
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
            CorePushAudit.RestoreAndStampUpdate(provider, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(provider);
    }
}
