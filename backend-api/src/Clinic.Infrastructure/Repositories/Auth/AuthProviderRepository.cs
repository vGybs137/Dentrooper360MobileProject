using Clinic.Application.Security.Authentication;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class AuthProviderRepository(ClinicDbContext db) : IAuthProviderRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<AuthProviderRecord?> GetByUsernameAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken)
    {
        AuthProviderRecord? record = await GetIncludingDeactivatedByUsernameAsync(
            customerId,
            username,
            cancellationToken);

        return record is { IsDeactivated: false } ? record : null;
    }

    public async Task<AuthProviderRecord?> GetByIdAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        AuthProviderRecord? record = await GetIncludingDeactivatedByIdAsync(
            customerId,
            providerId,
            cancellationToken);

        return record is { IsDeactivated: false } ? record : null;
    }

    public async Task<AuthProviderRecord?> GetIncludingDeactivatedByUsernameAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken)
    {
        string normalizedUsername = username.ToLowerInvariant();

        List<Provider> candidates = await _db.Providers
            .AsNoTracking()
            .Include(item => item.Person)
            .Include(item => item.Role)
            .Where(item =>
                item.CustomerId == customerId &&
                item.Username.ToLower() == normalizedUsername)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
            return null;

        Provider selected = candidates
            .OrderBy(item => item.DeletedAt is not null)
            .ThenBy(item => item.Person.DeletedAt is not null || !item.Person.IsActive)
            .First();

        return await MapAsync(selected, cancellationToken);
    }

    public async Task<AuthProviderRecord?> GetIncludingDeactivatedByIdAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        Provider? provider = await _db.Providers
            .AsNoTracking()
            .Include(item => item.Person)
            .Include(item => item.Role)
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.Id == providerId,
                cancellationToken);

        return provider is null ? null : await MapAsync(provider, cancellationToken);
    }

    public async Task UpdateLoginSuccessAsync(
        string providerId,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken)
    {
        Provider? provider = await _db.Providers
            .FirstOrDefaultAsync(item => item.Id == providerId, cancellationToken);

        if (provider is null)
            return;

        provider.LoginAttempts = 0;
        provider.IsLocked = false;
        provider.LockedUntil = null;
        provider.LastSuccessfulLogin = succeededAt;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateLoginFailureAsync(
        string providerId,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken)
    {
        Provider? provider = await _db.Providers
            .FirstOrDefaultAsync(item => item.Id == providerId, cancellationToken);

        if (provider is null)
            return;

        if (provider.IsLocked && provider.LockedUntil is { } lockedUntil && lockedUntil <= failedAt)
        {
            provider.IsLocked = false;
            provider.LockedUntil = null;
            provider.LoginAttempts = 0;
        }

        provider.LoginAttempts++;

        if (provider.LoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts)
        {
            provider.IsLocked = true;
            provider.LockedUntil = failedAt.Add(AuthLockoutDefaults.LockoutDuration);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePasswordHashAsync(
        string providerId,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        Provider? provider = await _db.Providers
            .FirstOrDefaultAsync(item => item.Id == providerId, cancellationToken);

        if (provider is null)
            return;

        provider.Password = passwordHash;
        provider.LastModifiedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthProviderRecord> MapAsync(Provider provider, CancellationToken cancellationToken)
    {
        List<ProviderClinicMembership> allMemberships = await _db.ProviderClinicMemberships
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == provider.CustomerId &&
                item.ProviderId == provider.Id)
            .ToListAsync(cancellationToken);

        ProviderClinicMembership? activeMembership = allMemberships
            .FirstOrDefault(item => item.DeletedAt == null && item.IsActive);

        bool membershipDeactivated = allMemberships.Count > 0 && activeMembership is null;
        bool isDeactivated = provider.DeletedAt is not null
            || provider.Person.DeletedAt is not null
            || !provider.Person.IsActive
            || membershipDeactivated;

        (MobileSyncScope syncScope, string? roleName) = ResolveRole(provider);

        return new AuthProviderRecord
        {
            Id = provider.Id,
            CustomerId = provider.CustomerId,
            PersonId = provider.PersonId,
            Username = provider.Username,
            Password = provider.Password,
            Color = provider.Color,
            LastSuccessfulLogin = provider.LastSuccessfulLogin,
            LoginAttempts = provider.LoginAttempts,
            IsLocked = provider.IsLocked,
            LockedUntil = provider.LockedUntil,
            FirstName = provider.Person.FirstName,
            FatherName = provider.Person.FatherName,
            LastName = provider.Person.LastName,
            EmailAddress = provider.Person.EmailAddress,
            SyncScope = syncScope,
            ScopeVersion = activeMembership?.ScopeVersion > 0 ? activeMembership.ScopeVersion : 1,
            RoleName = roleName,
            AccountId = activeMembership?.AccountId,
            IsDeactivated = isDeactivated
        };
    }

    private static (MobileSyncScope SyncScope, string? RoleName) ResolveRole(Provider provider)
    {
        if (provider.Role is not null)
            return (provider.Role.SyncScope, provider.Role.NormalizedName);

        return (MobileSyncScope.FullClinic, ProviderRoleNormalizedNames.Reception);
    }
}
