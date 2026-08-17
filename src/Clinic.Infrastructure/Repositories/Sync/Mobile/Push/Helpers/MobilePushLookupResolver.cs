using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push.Helpers;

public static class MobilePushLookupResolver
{
    public static async Task<IReadOnlyDictionary<string, string>> LoadGenderIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.Genders
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.NameEn,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadBloodTypeIdsByName(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.BloodTypes
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.Name,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadTitleIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.Titles
            .AsNoTracking()
            .Where(entity => entity.CustomerId == customerId && entity.DeletedAt == null)
            .ToDictionaryAsync(
                entity => entity.NameEn,
                entity => entity.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);
    }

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

    public static async Task<IReadOnlyDictionary<string, string>> LoadPaymentStatusIdsByNameEn(
        ClinicDbContext db,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await db.PaymentStatuses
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
