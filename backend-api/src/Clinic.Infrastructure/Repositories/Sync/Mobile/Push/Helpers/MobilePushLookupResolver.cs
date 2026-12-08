using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push.Helpers;

public static class MobilePushLookupResolver
{
    public static async Task<IReadOnlyDictionary<string, string>> LoadGenderIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        List<NamedCatalogRow> rows = await db.Genders
            .AsNoTracking()
            .Where(entity =>
                entity.DeletedAt == null &&
                (entity.CustomerId == customerId || entity.CustomerId == SyncServerScope.ServerCustomerId))
            .Select(entity => new NamedCatalogRow(entity.CustomerId, entity.NameEn, entity.Id))
            .ToListAsync(cancellationToken);

        return PreferClinicName(rows, customerId);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadBloodTypeIdsByName(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        List<NamedCatalogRow> rows = await db.BloodTypes
            .AsNoTracking()
            .Where(entity =>
                entity.DeletedAt == null &&
                (entity.CustomerId == customerId || entity.CustomerId == SyncServerScope.ServerCustomerId))
            .Select(entity => new NamedCatalogRow(entity.CustomerId, entity.Name, entity.Id))
            .ToListAsync(cancellationToken);

        return PreferClinicName(rows, customerId);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadTitleIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        List<NamedCatalogRow> rows = await db.Titles
            .AsNoTracking()
            .Where(entity =>
                entity.DeletedAt == null &&
                (entity.CustomerId == customerId || entity.CustomerId == SyncServerScope.ServerCustomerId))
            .Select(entity => new NamedCatalogRow(entity.CustomerId, entity.NameEn, entity.Id))
            .ToListAsync(cancellationToken);

        return PreferClinicName(rows, customerId);
    }

    /// <summary>
    /// Shared catalog names fill the map first. A row stored for the clinic replaces the shared id
    /// for the same name, so a clinic copy is not dropped.
    /// </summary>
    private static Dictionary<string, string> PreferClinicName(
        IReadOnlyList<NamedCatalogRow> rows,
        Guid customerId)
    {
        Dictionary<string, string> map = new(StringComparer.OrdinalIgnoreCase);

        foreach (NamedCatalogRow row in rows)
        {
            if (row.CustomerId == SyncServerScope.ServerCustomerId)
                map.TryAdd(row.Name, row.Id);
        }

        if (customerId == SyncServerScope.ServerCustomerId)
            return map;

        foreach (NamedCatalogRow row in rows)
        {
            if (row.CustomerId == customerId)
                map[row.Name] = row.Id;
        }

        return map;
    }

    private readonly record struct NamedCatalogRow(Guid CustomerId, string Name, string Id);

    public static async Task<IReadOnlyDictionary<string, string>> LoadServiceStatusIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.ServiceStatuses
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.NameEn,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadPaymentTypeIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.PaymentTypes
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.NameEn,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadPaymentMethodIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.PaymentMethods
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.NameEn,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadCurrencyIdsBySymbol(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.Currencies
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.Symbol,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static string? ResolveId(IReadOnlyDictionary<string, string> map, string? display) =>
        string.IsNullOrWhiteSpace(display) || !map.TryGetValue(display.Trim(), out string? id)
            ? null
            : id;
}
