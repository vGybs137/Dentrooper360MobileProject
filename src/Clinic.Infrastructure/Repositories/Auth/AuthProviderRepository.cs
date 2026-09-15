using Clinic.Application.Auth;
using Clinic.Application.Auth.Abstractions;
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
        string normalizedUsername = username.ToLowerInvariant();

        Provider? provider = await QueryLiveProviders(customerId)
            .FirstOrDefaultAsync(
                item => item.Username.ToLower() == normalizedUsername,
                cancellationToken);

        return provider is null ? null : await MapAsync(provider, cancellationToken);
    }

    public async Task<AuthProviderRecord?> GetByIdAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken)
    {
        Provider? provider = await QueryLiveProviders(customerId)
            .FirstOrDefaultAsync(item => item.Id == providerId, cancellationToken);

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

    private IQueryable<Provider> QueryLiveProviders(Guid customerId) =>
        _db.Providers
            .AsNoTracking()
            .Include(provider => provider.Person)
            .Include(provider => provider.Role)
            .Where(provider =>
                provider.CustomerId == customerId &&
                provider.DeletedAt == null);

    private async Task<AuthProviderRecord> MapAsync(Provider provider, CancellationToken cancellationToken)
    {
        ProviderClinicMembership? membership = await _db.ProviderClinicMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item =>
                    item.CustomerId == provider.CustomerId &&
                    item.ProviderId == provider.Id &&
                    item.DeletedAt == null &&
                    item.IsActive,
                cancellationToken);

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
            // Scope version still bumps from membership when roles change via membership tooling;
            // role-driven scope is the payload; version defaults to membership or 1.
            ScopeVersion = membership?.ScopeVersion > 0 ? membership.ScopeVersion : 1,
            RoleName = roleName,
            AccountId = membership?.AccountId
        };
    }

    private static (MobileSyncScope SyncScope, string? RoleName) ResolveRole(Provider provider)
    {
        if (provider.Role is not null)
            return (provider.Role.SyncScope, provider.Role.NormalizedName);

        return (MobileSyncScope.FullClinic, ProviderRoleNormalizedNames.Reception);
    }
}
