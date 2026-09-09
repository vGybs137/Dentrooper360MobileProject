using Clinic.Application.Auth.Abstractions;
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
            return [Synthesize(customerId, providerId)];

        List<ProviderClinicMembership> memberships = await QueryLive()
            .Where(item => item.AccountId == anchor.AccountId)
            .OrderBy(item => item.ClinicDisplayName)
            .ThenBy(item => item.CustomerId)
            .ToListAsync(cancellationToken);

        return memberships.ConvertAll(Map);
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

        return membership is null ? Synthesize(customerId, providerId) : Map(membership);
    }

    private IQueryable<ProviderClinicMembership> QueryLive() =>
        _db.ProviderClinicMemberships
            .AsNoTracking()
            .Where(item => item.DeletedAt == null && item.IsActive);

    private static ProviderClinicMembershipRecord Synthesize(Guid customerId, string providerId) =>
        new()
        {
            Id = Guid.Empty,
            AccountId = Guid.Empty,
            CustomerId = customerId,
            ProviderId = providerId,
            ClinicDisplayName = null,
            SyncScope = MobileSyncScope.FullClinic,
            ScopeVersion = 1,
            IsActive = true
        };

    private static ProviderClinicMembershipRecord Map(ProviderClinicMembership membership) =>
        new()
        {
            Id = membership.Id,
            AccountId = membership.AccountId,
            CustomerId = membership.CustomerId,
            ProviderId = membership.ProviderId,
            ClinicDisplayName = membership.ClinicDisplayName,
            SyncScope = membership.SyncScope,
            ScopeVersion = membership.ScopeVersion,
            IsActive = membership.IsActive
        };
}
