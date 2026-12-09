using Clinic.Contracts.Common;
using Clinic.Domain;
using Clinic.Sync.Core.Push.Context;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;

public static class CorePushLookups
{
    public static string[] DistinctIds(IEnumerable<string?> ids)
    {
        return [.. ids
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    public static Guid[] DistinctIds(IEnumerable<Guid> ids)
    {
        return [.. ids.Distinct()];
    }

    public static Guid[] DistinctIds(IEnumerable<Guid?> ids)
    {
        return [.. ids
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()];
    }

    public static Task<Dictionary<string, T>> LoadByStringId<T>(
        IQueryable<T> query,
        Guid customerId,
        string[] ids,
        CancellationToken cancellationToken)
        where T : class, IStringKeyedEntity
    {
        return query
            .Where(entity => entity.CustomerId == customerId && ids.Contains(entity.Id))
            .ToDictionaryAsync(
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static Task<Dictionary<Guid, T>> LoadByGuidId<T>(
        IQueryable<T> query,
        Guid customerId,
        Guid[] ids,
        CancellationToken cancellationToken)
        where T : class, IGuidKeyedEntity
    {
        return query
            .Where(entity => entity.CustomerId == customerId && ids.Contains(entity.Id))
            .ToDictionaryAsync(entity => entity.Id, cancellationToken);
    }

    public static async Task<HashSet<string>> LoadValidStringIds<T>(
        IQueryable<T> query,
        Guid customerId,
        string[] ids,
        CancellationToken cancellationToken)
        where T : class, IStringKeyedEntity, IAuditableEntity
    {
        if (ids.Length == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await query
            .Where(entity =>
                entity.CustomerId == customerId &&
                entity.DeletedAt == null &&
                ids.Contains(entity.Id))
            .Select(entity => entity.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public static async Task<HashSet<string>> LoadValidStringIdsForClinicOrShared<T>(
        IQueryable<T> query,
        Guid customerId,
        string[] ids,
        CancellationToken cancellationToken)
        where T : class, IStringKeyedEntity, IAuditableEntity
    {
        HashSet<string> clinic = await LoadValidStringIds(query, customerId, ids, cancellationToken);
        if (customerId == Guid.Empty)
            return clinic;

        clinic.UnionWith(await LoadValidStringIds(query, Guid.Empty, ids, cancellationToken));
        return clinic;
    }

    public static async Task<HashSet<Guid>> LoadValidGuidIds<T>(
        IQueryable<T> query,
        Guid customerId,
        Guid[] ids,
        CancellationToken cancellationToken)
        where T : class, IGuidKeyedEntity, IAuditableEntity
    {
        if (ids.Length == 0)
            return [];

        return (await query
            .Where(entity =>
                entity.CustomerId == customerId &&
                entity.DeletedAt == null &&
                ids.Contains(entity.Id))
            .Select(entity => entity.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet();
    }

    public static bool TryGetCanonicalId(HashSet<string> storedIds, string? value, out string canonicalId)
    {
        canonicalId = string.Empty;

        if (string.IsNullOrWhiteSpace(value) || storedIds.Count == 0)
            return false;

        foreach (string storedId in storedIds)
        {
            if (!string.Equals(storedId, value, StringComparison.OrdinalIgnoreCase))
                continue;

            canonicalId = storedId;
            return true;
        }

        return false;
    }

    public static string? ClearMissingOptional(
        CorePushSyncContext context,
        string? value,
        HashSet<string> validIds,
        string code,
        string message)
    {
        if (value is null)
            return null;

        if (TryGetCanonicalId(validIds, value, out string canonicalId))
            return canonicalId;

        context.Results.AddWarning(new ResponseError
        {
            Code = code,
            Message = message
        });

        return null;
    }

    public static Guid? ClearMissingOptional(
        CorePushSyncContext context,
        Guid? value,
        HashSet<Guid> validIds,
        string code,
        string message)
    {
        if (value is null || validIds.Contains(value.Value))
            return value;

        context.Results.AddWarning(new ResponseError
        {
            Code = code,
            Message = message
        });

        return null;
    }
}
