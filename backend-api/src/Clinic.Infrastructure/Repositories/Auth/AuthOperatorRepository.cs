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
        List<Operator> matches = await FindUsernameMatchesAsync(
            customerId,
            username,
            cancellationToken);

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

    public async Task<AuthOperatorRecord?> GetEligibilityByIdAsync(
        Guid customerId,
        Guid operatorId,
        CancellationToken cancellationToken)
    {
        EligibilitySnapshot? snapshot = await _db.Operators
            .AsNoTracking()
            .Where(item => item.CustomerId == customerId && item.Id == operatorId)
            .Select(item => new EligibilitySnapshot
            {
                Id = item.Id,
                CustomerId = item.CustomerId,
                CoreId = item.CoreId,
                Username = item.Username,
                DisplayName = item.DisplayName,
                ProviderId = item.ProviderId,
                RoleId = item.RoleId,
                IsActive = item.IsActive,
                IsAccountEnabled = item.IsAccountEnabled,
                IsLocked = item.IsLocked,
                HasExpiry = item.HasExpiry,
                ExpiresAt = item.ExpiresAt,
                FailedLoginAttempts = item.FailedLoginAttempts,
                LockedUntil = item.LockedUntil,
                LastSuccessfulLoginAt = item.LastSuccessfulLoginAt,
                ProviderDeletedAt = _db.Providers
                    .Where(provider =>
                        provider.CustomerId == item.CustomerId &&
                        provider.Id == item.ProviderId)
                    .Select(provider => provider.DeletedAt)
                    .FirstOrDefault(),
                PersonDeletedAt = _db.Providers
                    .Where(provider =>
                        provider.CustomerId == item.CustomerId &&
                        provider.Id == item.ProviderId)
                    .Select(provider => provider.Person.DeletedAt)
                    .FirstOrDefault(),
                PersonIsActive = _db.Providers
                    .Where(provider =>
                        provider.CustomerId == item.CustomerId &&
                        provider.Id == item.ProviderId)
                    .Select(provider => (bool?)provider.Person.IsActive)
                    .FirstOrDefault(),
                ProviderExists = _db.Providers.Any(provider =>
                    provider.CustomerId == item.CustomerId &&
                    provider.Id == item.ProviderId),
                HasMemberships = _db.ProviderClinicMemberships.Any(membership =>
                    membership.CustomerId == item.CustomerId &&
                    membership.ProviderId == item.ProviderId),
                HasActiveMembership = _db.ProviderClinicMemberships.Any(membership =>
                    membership.CustomerId == item.CustomerId &&
                    membership.ProviderId == item.ProviderId &&
                    membership.DeletedAt == null &&
                    membership.IsActive)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return snapshot is null ? null : MapEligibility(snapshot);
    }

    public async Task<AuthOperatorRecord?> RecordLoginFailureAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            DateTimeOffset lockedUntil = failedAt.Add(AuthLockoutDefaults.LockoutDuration);
            int maxFailedAttempts = AuthLockoutDefaults.MaxFailedAttempts;

            // One UPDATE owns both the counter and the lockout transition. SQL SET clauses
            // evaluate against the pre-update row, so concurrent failures cannot interleave
            // between increment and lock write.
            int updated = await _db.Operators
                .Where(item => item.CustomerId == customerId && item.Id == operatorId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.FailedLoginAttempts,
                            item => item.LockedUntil != null && item.LockedUntil <= failedAt
                                ? 1
                                : item.FailedLoginAttempts + 1)
                        .SetProperty(
                            item => item.LockedUntil,
                            item =>
                                item.LockedUntil != null && item.LockedUntil > failedAt
                                    ? item.LockedUntil
                                    : (item.LockedUntil != null && item.LockedUntil <= failedAt
                                        ? 1
                                        : item.FailedLoginAttempts + 1) >= maxFailedAttempts
                                        ? lockedUntil
                                        : item.LockedUntil != null && item.LockedUntil <= failedAt
                                            ? (DateTimeOffset?)null
                                            : item.LockedUntil),
                    cancellationToken);

            if (updated == 0)
                return null;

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

            bool currentlyLocked = tracked.LockedUntil is { } activeLock && activeLock > failedAt;
            if (tracked.LockedUntil is { } expiredLock && expiredLock <= failedAt)
            {
                tracked.FailedLoginAttempts = 0;
                tracked.LockedUntil = null;
            }

            tracked.FailedLoginAttempts++;
            if (!currentlyLocked && tracked.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts)
                tracked.LockedUntil = failedAt.Add(AuthLockoutDefaults.LockoutDuration);

            await _db.SaveChangesAsync(cancellationToken);
            return await MapAsync(tracked, cancellationToken);
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    public async Task<bool> RecordLoginSuccessAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int updated = await _db.Operators
                .Where(item =>
                    item.CustomerId == customerId &&
                    item.Id == operatorId &&
                    item.IsActive &&
                    item.IsAccountEnabled &&
                    !item.IsLocked &&
                    item.ProviderId != null &&
                    item.ProviderId != string.Empty &&
                    (item.LockedUntil == null || item.LockedUntil <= succeededAt) &&
                    (!item.HasExpiry || (item.ExpiresAt != null && item.ExpiresAt > succeededAt)))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.FailedLoginAttempts, 0)
                        .SetProperty(item => item.LockedUntil, (DateTimeOffset?)null)
                        .SetProperty(item => item.LastSuccessfulLoginAt, succeededAt),
                    cancellationToken);

            return updated == 1;
        }

        await InMemoryGate.WaitAsync(cancellationToken);
        try
        {
            Operator? tracked = await _db.Operators
                .FirstOrDefaultAsync(
                    item => item.CustomerId == customerId && item.Id == operatorId,
                    cancellationToken);
            if (tracked is null || !CanRecordSuccess(tracked, succeededAt))
                return false;

            tracked.FailedLoginAttempts = 0;
            tracked.LockedUntil = null;
            tracked.LastSuccessfulLoginAt = succeededAt;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        finally
        {
            InMemoryGate.Release();
        }
    }

    private async Task<List<Operator>> FindUsernameMatchesAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken)
    {
        IQueryable<Operator> tenantOperators = _db.Operators
            .AsNoTracking()
            .Where(item => item.CustomerId == customerId);

        if (_db.Database.IsSqlServer())
        {
            // Equality can use IX_operators_customer_id_username when the database collation
            // is case-insensitive. SQL Server default collations are typically CI.
            List<Operator> equalityMatches = await tenantOperators
                .Where(item => item.Username == username)
                .Take(2)
                .ToListAsync(cancellationToken);

            if (equalityMatches.Count > 1)
                return equalityMatches;
        }

        // Preserve approved case-insensitive matching. LOWER(username) is not sargable
        // on IX_operators_customer_id_username; remaining collation dependency is documented.
        string normalizedUsername = username.ToLowerInvariant();
        return await tenantOperators
            .Where(item => item.Username.ToLower() == normalizedUsername)
            .Take(2)
            .ToListAsync(cancellationToken);
    }

    private static bool CanRecordSuccess(Operator operatorAccount, DateTimeOffset succeededAt) =>
        operatorAccount.IsActive
        && operatorAccount.IsAccountEnabled
        && !operatorAccount.IsLocked
        && !string.IsNullOrWhiteSpace(operatorAccount.ProviderId)
        && (operatorAccount.LockedUntil is null || operatorAccount.LockedUntil <= succeededAt)
        && !(operatorAccount.HasExpiry &&
             (operatorAccount.ExpiresAt is null || operatorAccount.ExpiresAt <= succeededAt));

    private static AuthOperatorRecord MapEligibility(EligibilitySnapshot snapshot)
    {
        bool providerIneligible = true;
        if (!string.IsNullOrWhiteSpace(snapshot.ProviderId) && snapshot.ProviderExists)
        {
            bool membershipDeactivated = snapshot.HasMemberships && !snapshot.HasActiveMembership;
            providerIneligible = snapshot.ProviderDeletedAt is not null
                || snapshot.PersonDeletedAt is not null
                || snapshot.PersonIsActive != true
                || membershipDeactivated;
        }

        return new AuthOperatorRecord
        {
            Id = snapshot.Id,
            CustomerId = snapshot.CustomerId,
            CoreId = snapshot.CoreId,
            Username = snapshot.Username,
            Password = string.Empty,
            DisplayName = snapshot.DisplayName,
            ProviderId = snapshot.ProviderId,
            RoleId = snapshot.RoleId,
            IsActive = snapshot.IsActive,
            IsAccountEnabled = snapshot.IsAccountEnabled,
            IsLocked = snapshot.IsLocked,
            HasExpiry = snapshot.HasExpiry,
            ExpiresAt = snapshot.ExpiresAt,
            FailedLoginAttempts = snapshot.FailedLoginAttempts,
            LockedUntil = snapshot.LockedUntil,
            LastSuccessfulLoginAt = snapshot.LastSuccessfulLoginAt,
            IsProviderUnlinkedOrIneligible = providerIneligible
        };
    }

    private sealed class EligibilitySnapshot
    {
        public required Guid Id { get; init; }

        public required Guid CustomerId { get; init; }

        public required string CoreId { get; init; }

        public required string Username { get; init; }

        public string? DisplayName { get; init; }

        public string? ProviderId { get; init; }

        public required Guid RoleId { get; init; }

        public required bool IsActive { get; init; }

        public required bool IsAccountEnabled { get; init; }

        public required bool IsLocked { get; init; }

        public required bool HasExpiry { get; init; }

        public DateTimeOffset? ExpiresAt { get; init; }

        public required int FailedLoginAttempts { get; init; }

        public DateTimeOffset? LockedUntil { get; init; }

        public DateTimeOffset? LastSuccessfulLoginAt { get; init; }

        public DateTimeOffset? ProviderDeletedAt { get; init; }

        public DateTimeOffset? PersonDeletedAt { get; init; }

        public bool? PersonIsActive { get; init; }

        public required bool ProviderExists { get; init; }

        public required bool HasMemberships { get; init; }

        public required bool HasActiveMembership { get; init; }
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
