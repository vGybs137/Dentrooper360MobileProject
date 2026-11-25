using Clinic.Application.Security.Crypto;
using Clinic.Contracts.Common;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Providers;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncProviderRepository(
    ClinicDbContext db,
    IProviderPasswordProtector passwordProtector) : ICorePushSyncTableRepository<CorePushProviderSyncEntity>
{
    private readonly ClinicDbContext _db = db;
    private readonly IProviderPasswordProtector _passwordProtector = passwordProtector;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushProviderSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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

        Dictionary<string, string> roleIdsByKey = await LoadRoleLookupAsync(cancellationToken);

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

            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (!TryResolveRoleId(entity.RoleId, roleIdsByKey, out string resolvedRoleId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_PROVIDER_ROLE_NOT_FOUND",
                        Message = $"Provider with core_id '{entity.CoreId}' references role_id '{entity.RoleId}' that does not exist."
                    });
                    continue;
                }

                entity.RoleId = resolvedRoleId;

                try
                {
                    entity.Password = _passwordProtector.NormalizeCorePassword(entity.Password!);
                }
                catch (ArgumentException)
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_PROVIDER_PASSWORD_INVALID",
                        Message = $"Provider with core_id '{entity.CoreId}' has a password that is not a SHA-256 hex digest, a salted Core hash, or a desktop password hash."
                    });
                    continue;
                }
            }

            CorePushStringKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                providersById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                provider => _db.Add(provider),
                "Provider");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushProviderSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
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

        Dictionary<string, string> roleIdsByKey = await LoadRoleLookupAsync(cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Provider> rows = new(syncEntities.Count);

        foreach (CorePushProviderSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (!validPersonIds.Contains(entity.PersonId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_PROVIDER_PERSON_NOT_FOUND",
                    Message = $"Provider with core_id '{entity.CoreId}' references person_id '{entity.PersonId}' that does not exist."
                });
                continue;
            }

            if (!TryResolveRoleId(entity.RoleId, roleIdsByKey, out string resolvedRoleId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_PROVIDER_ROLE_NOT_FOUND",
                    Message = $"Provider with core_id '{entity.CoreId}' references role_id '{entity.RoleId}' that does not exist."
                });
                continue;
            }

            entity.RoleId = resolvedRoleId;

            try
            {
                entity.Password = _passwordProtector.NormalizeCorePassword(entity.Password!);
            }
            catch (ArgumentException)
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_PROVIDER_PASSWORD_INVALID",
                    Message = $"Provider with core_id '{entity.CoreId}' has a password that is not a SHA-256 hex digest, a salted Core hash, or a desktop password hash."
                });
                continue;
            }

            if (providersById.TryGetValue(entity.Id, out Provider? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Provider created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            providersById[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "providers",
            CoreFirstSyncBulkColumns.Providers,
            rows,
            provider =>
            [
                provider.Id,
                provider.CoreId,
                provider.CustomerId,
                provider.PersonId,
                provider.Username,
                provider.Password,
                provider.Color,
                provider.RoleId,
                provider.LastSuccessfulLogin,
                provider.LoginAttempts,
                provider.IsLocked,
                provider.LockedUntil,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    provider.CreatedByProviderId!,
                    provider.UpdatedByProviderId,
                    provider.DeletedByProviderId,
                    provider.CreatedAt,
                    provider.UpdatedAt,
                    provider.DeletedAt,
                    provider.LastSyncedAt,
                    provider.LastModifiedAt)
            ],
            cancellationToken);
    }

    private async Task<Dictionary<string, string>> LoadRoleLookupAsync(CancellationToken cancellationToken)
    {
        List<Role> roles = await _db.Roles.AsNoTracking().ToListAsync(cancellationToken);
        Dictionary<string, string> map = new(StringComparer.OrdinalIgnoreCase);

        foreach (Role role in roles)
        {
            map[role.Id] = role.Id;
            map[role.NormalizedName] = role.Id;
        }

        return map;
    }

    private static bool TryResolveRoleId(
        string roleKey,
        IReadOnlyDictionary<string, string> roleIdsByKey,
        out string roleId)
    {
        if (roleIdsByKey.TryGetValue(roleKey, out string? resolved))
        {
            roleId = resolved;
            return true;
        }

        roleId = string.Empty;
        return false;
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
        provider.RoleId = entity.RoleId;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(provider, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(provider);
    }
}
