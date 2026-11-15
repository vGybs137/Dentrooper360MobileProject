using Clinic.Application.Auth.Abstractions;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class ProviderClinicMembershipRepository(ClinicDbContext db)
    : IProviderClinicMembershipRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<ProviderClinicMembershipRecord>> ListForProviderAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        ProviderClinicMembership? anchor = await QueryLive()
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.ProviderId == providerId,
                cancellationToken);

        if (anchor is null)
            return [await SynthesizeAsync(customerId, providerId, cancellationToken)];

        List<ProviderClinicMembership> memberships = await QueryLive()
            .Where(item => item.AccountId == anchor.AccountId)
            .OrderBy(item => item.ClinicDisplayName)
            .ThenBy(item => item.CustomerId)
            .ToListAsync(cancellationToken);

        List<ProviderClinicMembershipRecord> results = new(memberships.Count);
        foreach (ProviderClinicMembership membership in memberships)
            results.Add(await MapAsync(membership, cancellationToken));

        return results;
    }

    public async Task<ProviderClinicMembershipRecord?> GetForProviderAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        ProviderClinicMembership? membership = await QueryLive()
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.ProviderId == providerId,
                cancellationToken);

        return membership is null
            ? await SynthesizeAsync(customerId, providerId, cancellationToken)
            : await MapAsync(membership, cancellationToken);
    }

    private IQueryable<ProviderClinicMembership> QueryLive() =>
        _db.ProviderClinicMemberships
            .AsNoTracking()
            .Where(item => item.DeletedAt == null && item.IsActive);

    private async Task<ProviderClinicMembershipRecord> SynthesizeAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        (MobileSyncScope syncScope, string? roleName) = await ResolveProviderRoleAsync(
            customerId,
            providerId,
            cancellationToken);

        return new ProviderClinicMembershipRecord
        {
            Id = Guid.Empty,
            AccountId = Guid.Empty,
            CustomerId = customerId,
            ProviderId = providerId,
            ClinicDisplayName = null,
            SyncScope = syncScope,
            ScopeVersion = 1,
            RoleName = roleName,
            IsActive = true
        };
    }

    private async Task<ProviderClinicMembershipRecord> MapAsync(
        ProviderClinicMembership membership,
        CancellationToken cancellationToken)
    {
        (MobileSyncScope syncScope, string? roleName) = await ResolveProviderRoleAsync(
            membership.CustomerId,
            membership.ProviderId,
            cancellationToken);

        return new ProviderClinicMembershipRecord
        {
            Id = membership.Id,
            AccountId = membership.AccountId,
            CustomerId = membership.CustomerId,
            ProviderId = membership.ProviderId,
            ClinicDisplayName = membership.ClinicDisplayName,
            SyncScope = syncScope,
            ScopeVersion = membership.ScopeVersion > 0 ? membership.ScopeVersion : 1,
            RoleName = roleName,
            IsActive = membership.IsActive
        };
    }

    private async Task<(MobileSyncScope SyncScope, string? RoleName)> ResolveProviderRoleAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        var role = await _db.Providers
            .AsNoTracking()
            .Where(provider =>
                provider.CustomerId == customerId &&
                provider.Id == providerId &&
                provider.DeletedAt == null)
            .Select(provider => provider.Role == null
                ? null
                : new { provider.Role.SyncScope, provider.Role.NormalizedName })
            .FirstOrDefaultAsync(cancellationToken);

        if (role is null)
            return (MobileSyncScope.FullClinic, ProviderRoleNormalizedNames.Reception);

        return (role.SyncScope, role.NormalizedName);
    }
}
