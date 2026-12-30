using Clinic.Application.Security.Authentication;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class AuthOperatorRepository(ClinicDbContext db) : IAuthOperatorRepository
{
    private static readonly SemaphoreSlim InMemoryGate = new(1, 1);
    private readonly ClinicDbContext _db = db;

    public async Task<AuthOperatorLookupResult> FindByCustomerAndUsernameAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken)
    {
        string normalizedUsername = username.ToLowerInvariant();

        List<Operator> matches = await _db.Operators
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == customerId &&
                item.Username.ToLower() == normalizedUsername)
            .ToListAsync(cancellationToken);

        if (matches.Count == 0)
            return AuthOperatorLookupResult.Missing;

        if (matches.Count > 1)
            return AuthOperatorLookupResult.Ambiguous;

        return AuthOperatorLookupResult.Found(await MapAsync(matches[0], cancellationToken));
    }

    public async Task<AuthOperatorRecord?> GetByIdAsync(
        Guid customerId,
        Guid operatorId,
        CancellationToken cancellationToken)
    {
        Operator? operatorAccount = await _db.Operators
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.Id == operatorId,
                cancellationToken);

        return operatorAccount is null ? null : await MapAsync(operatorAccount, cancellationToken);
    }

    public async Task<AuthOperatorRecord?> RecordLoginFailureAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int updated = await _db.Operators
                .Where(item => item.CustomerId == customerId && item.Id == operatorId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        item => item.FailedLoginAttempts,
                        item => item.LockedUntil != null && item.LockedUntil <= failedAt
                            ? 1
                            : item.FailedLoginAttempts + 1),
                    cancellationToken);

            if (updated == 0)
                return null;

            Operator? afterIncrement = await _db.Operators
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == operatorId,
                    cancellationToken);

            if (afterIncrement is null)
                return null;

            if (afterIncrement.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts)
            {
                DateTimeOffset lockedUntil = failedAt.Add(AuthLockoutDefaults.LockoutDuration);
                await _db.Operators
                    .Where(item => item.CustomerId == customerId && item.Id == operatorId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(item => item.LockedUntil, lockedUntil),
                        cancellationToken);
            }
            else if (afterIncrement.LockedUntil is { } expiredLock && expiredLock <= failedAt)
            {
                await _db.Operators
                    .Where(item => item.CustomerId == customerId && item.Id == operatorId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(item => item.LockedUntil, (DateTimeOffset?)null),
                        cancellationToken);
            }

            return await GetByIdAsync(customerId, operatorId, cancellationToken);
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            Operator? tracked = await _db.Operators
                .FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == operatorId,
                    cancellationToken);
            if (tracked is null)
                return null;

            if (tracked.LockedUntil is { } expiredLock && expiredLock <= failedAt)
            {
                tracked.FailedLoginAttempts = 0;
                tracked.LockedUntil = null;
            }

            tracked.FailedLoginAttempts++;
            if (tracked.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts)
                tracked.LockedUntil = failedAt.Add(AuthLockoutDefaults.LockoutDuration);

            await _db.SaveChangesAsync(cancellationToken);
            return await MapAsync(tracked, cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task RecordLoginSuccessAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            await _db.Operators
                .Where(item => item.CustomerId == customerId && item.Id == operatorId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.FailedLoginAttempts, 0)
                        .SetProperty(item => item.LockedUntil, (DateTimeOffset?)null)
                        .SetProperty(item => item.LastSuccessfulLoginAt, succeededAt),
                    cancellationToken);
            return;
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            Operator? tracked = await _db.Operators
                .FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == operatorId,
                    cancellationToken);
            if (tracked is null)
                return;

            tracked.FailedLoginAttempts = 0;
            tracked.LockedUntil = null;
            tracked.LastSuccessfulLoginAt = succeededAt;
            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private async Task<AuthOperatorRecord> MapAsync(Operator operatorAccount, CancellationToken cancellationToken)
    {
        bool providerIneligible = true;
        if (!string.IsNullOrWhiteSpace(operatorAccount.ProviderId))
        {
            Provider? provider = await _db.Providers
                .AsNoTracking()
                .Include(item => item.Person)
                .FirstOrDefaultAsync(
                    item => item.CustomerId == operatorAccount.CustomerId && item.Id == operatorAccount.ProviderId,
                    cancellationToken);

            if (provider is not null)
            {
                List<ProviderClinicMembership> memberships = await _db.ProviderClinicMemberships
                    .AsNoTracking()
                    .Where(item =>
                        item.CustomerId == provider.CustomerId &&
                        item.ProviderId == provider.Id)
                    .ToListAsync(cancellationToken);

                bool membershipDeactivated = memberships.Count > 0
                    && memberships.All(item => item.DeletedAt is not null || !item.IsActive);

                providerIneligible = provider.DeletedAt is not null
                    || provider.Person.DeletedAt is not null
                    || !provider.Person.IsActive
                    || membershipDeactivated;
            }
        }

        return new AuthOperatorRecord
        {
            Id = operatorAccount.Id,
            CustomerId = operatorAccount.CustomerId,
            CoreId = operatorAccount.CoreId,
            Username = operatorAccount.Username,
            Password = operatorAccount.Password,
            DisplayName = operatorAccount.DisplayName,
            ProviderId = operatorAccount.ProviderId,
            RoleId = operatorAccount.RoleId,
            IsActive = operatorAccount.IsActive,
            IsAccountEnabled = operatorAccount.IsAccountEnabled,
            IsLocked = operatorAccount.IsLocked,
            HasExpiry = operatorAccount.HasExpiry,
            ExpiresAt = operatorAccount.ExpiresAt,
            FailedLoginAttempts = operatorAccount.FailedLoginAttempts,
            LockedUntil = operatorAccount.LockedUntil,
            LastSuccessfulLoginAt = operatorAccount.LastSuccessfulLoginAt,
            IsProviderUnlinkedOrIneligible = providerIneligible
        };
    }
}
