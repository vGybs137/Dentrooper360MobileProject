using Clinic.Application.Security.Authentication;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class AuthOperatorLockoutConcurrencyTests : IDisposable
{
    private readonly string _dbFilePath = Path.Combine(
        Path.GetTempPath(),
        $"dentrooper360-operator-lockout-{Guid.NewGuid():N}.db");
    private readonly ClinicDbContext _db;
    private readonly Guid _customerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private readonly Guid _operatorId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    public AuthOperatorLockoutConcurrencyTests()
    {
        _db = CreateContext();
        _db.Database.EnsureCreated();
        SeedLegacyRoles(_db);
        SeedOperator(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        SqliteConnection.ClearAllPools();
        try
        {
            if (File.Exists(_dbFilePath))
                File.Delete(_dbFilePath);
        }
        catch (IOException)
        {
            // Temp SQLite files can remain locked briefly after pool clear.
        }
    }

    [Fact]
    public async Task ConcurrentFailedLogins_IncrementTheOperatorCounterAtomically()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        const int attempts = 8;

        Task[] failures = Enumerable.Range(0, attempts)
            .Select(_ => Task.Run(async () =>
            {
                await using ClinicDbContext db = CreateContext();
                AuthOperatorRepository repository = new(db);
                await repository.RecordLoginFailureAsync(
                    _customerId,
                    _operatorId,
                    now,
                    CancellationToken.None);
            }))
            .ToArray();

        await Task.WhenAll(failures);

        await using ClinicDbContext verify = CreateContext();
        Operator operatorAccount = await verify.Operators.SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(attempts, operatorAccount.FailedLoginAttempts);
        Assert.NotNull(operatorAccount.LockedUntil);
        Assert.Equal(now.Add(AuthLockoutDefaults.LockoutDuration), operatorAccount.LockedUntil);
        Assert.False(operatorAccount.IsLocked);
        Assert.True(operatorAccount.IsActive);
        Assert.True(operatorAccount.IsAccountEnabled);
    }

    [Fact]
    public async Task ConcurrentMixedSuccessAndFailure_DoesNotClearAConcurrentLockout()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        const int failures = 8;

        Task[] attempts =
        [
            .. Enumerable.Range(0, failures).Select(_ => Task.Run(async () =>
            {
                await using ClinicDbContext db = CreateContext();
                AuthOperatorRepository repository = new(db);
                await repository.RecordLoginFailureAsync(
                    _customerId,
                    _operatorId,
                    now,
                    CancellationToken.None);
            })),
            .. Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
            {
                await using ClinicDbContext db = CreateContext();
                AuthOperatorRepository repository = new(db);
                await repository.RecordLoginSuccessAsync(
                    _customerId,
                    _operatorId,
                    now,
                    CancellationToken.None);
            }))
        ];

        await Task.WhenAll(attempts);

        await using ClinicDbContext verify = CreateContext();
        Operator operatorAccount = await verify.Operators.SingleAsync(item => item.Id == _operatorId);
        Assert.False(operatorAccount.IsLocked);
        Assert.True(operatorAccount.IsActive);
        Assert.True(operatorAccount.IsAccountEnabled);
        Assert.True(operatorAccount.FailedLoginAttempts >= 0);
        if (operatorAccount.LockedUntil is { } lockedUntil && lockedUntil > now)
            Assert.True(operatorAccount.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts);
    }

    [Fact]
    public async Task FifthFailedLogin_LocksTheOperatorAtomically()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        AuthOperatorRepository repository = new(_db);

        for (int attempt = 1; attempt < AuthLockoutDefaults.MaxFailedAttempts; attempt++)
        {
            AuthOperatorRecord? afterFailure = await repository.RecordLoginFailureAsync(
                _customerId,
                _operatorId,
                now,
                CancellationToken.None);
            Assert.NotNull(afterFailure);
            Assert.Equal(attempt, afterFailure.FailedLoginAttempts);
            Assert.Null(afterFailure.LockedUntil);
        }

        AuthOperatorRecord? locked = await repository.RecordLoginFailureAsync(
            _customerId,
            _operatorId,
            now,
            CancellationToken.None);
        Assert.NotNull(locked);
        Assert.Equal(AuthLockoutDefaults.MaxFailedAttempts, locked.FailedLoginAttempts);
        Assert.Equal(now.Add(AuthLockoutDefaults.LockoutDuration), locked.LockedUntil);
        Assert.False(locked.IsLocked);
    }

    [Fact]
    public async Task ExpiredLockout_FailureResetsTheCounterAndClearsTheLock()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        Operator operatorAccount = await _db.Operators.SingleAsync(item => item.Id == _operatorId);
        operatorAccount.FailedLoginAttempts = AuthLockoutDefaults.MaxFailedAttempts;
        operatorAccount.LockedUntil = now.AddMinutes(-1);
        await _db.SaveChangesAsync();

        await using ClinicDbContext db = CreateContext();
        AuthOperatorRepository repository = new(db);
        AuthOperatorRecord? afterFailure = await repository.RecordLoginFailureAsync(
            _customerId,
            _operatorId,
            now,
            CancellationToken.None);

        Assert.NotNull(afterFailure);
        Assert.Equal(1, afterFailure.FailedLoginAttempts);
        Assert.Null(afterFailure.LockedUntil);
        Assert.False(afterFailure.IsLocked);
    }

    [Fact]
    public async Task ExpiredLockout_SuccessIsAllowedAndResetsMobileState()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        Operator operatorAccount = await _db.Operators.SingleAsync(item => item.Id == _operatorId);
        operatorAccount.FailedLoginAttempts = AuthLockoutDefaults.MaxFailedAttempts;
        operatorAccount.LockedUntil = now.AddMinutes(-1);
        await _db.SaveChangesAsync();

        await using ClinicDbContext db = CreateContext();
        AuthOperatorRepository repository = new(db);
        bool recorded = await repository.RecordLoginSuccessAsync(
            _customerId,
            _operatorId,
            now,
            CancellationToken.None);

        Assert.True(recorded);
        Operator updated = await db.Operators.AsNoTracking().SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(0, updated.FailedLoginAttempts);
        Assert.Null(updated.LockedUntil);
        Assert.Equal(now, updated.LastSuccessfulLoginAt);
        Assert.False(updated.IsLocked);
    }

    [Fact]
    public async Task ActiveLockout_OrderedFailures_DoNotShortenExistingExpiration()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        DateTimeOffset lockedUntil = now.AddMinutes(10);
        Operator operatorAccount = await _db.Operators.SingleAsync(item => item.Id == _operatorId);
        operatorAccount.FailedLoginAttempts = AuthLockoutDefaults.MaxFailedAttempts;
        operatorAccount.LockedUntil = lockedUntil;
        await _db.SaveChangesAsync();

        AuthOperatorRepository repository = new(_db);
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            AuthOperatorRecord? afterFailure = await repository.RecordLoginFailureAsync(
                _customerId,
                _operatorId,
                now.AddSeconds(attempt),
                CancellationToken.None);
            Assert.NotNull(afterFailure);
            Assert.Equal(lockedUntil, afterFailure.LockedUntil);
        }

        Operator updated = await _db.Operators.AsNoTracking().SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(lockedUntil, updated.LockedUntil);
        Assert.True(updated.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts);
        Assert.False(updated.IsLocked);
    }

    [Fact]
    public async Task ActiveLockout_ConcurrentFailures_DoNotShortenExistingExpiration()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        DateTimeOffset lockedUntil = now.AddMinutes(10);
        Operator operatorAccount = await _db.Operators.SingleAsync(item => item.Id == _operatorId);
        operatorAccount.FailedLoginAttempts = AuthLockoutDefaults.MaxFailedAttempts;
        operatorAccount.LockedUntil = lockedUntil;
        await _db.SaveChangesAsync();

        Task[] failures = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(async () =>
            {
                await using ClinicDbContext db = CreateContext();
                AuthOperatorRepository repository = new(db);
                await repository.RecordLoginFailureAsync(
                    _customerId,
                    _operatorId,
                    now,
                    CancellationToken.None);
            }))
            .ToArray();

        await Task.WhenAll(failures);

        await using ClinicDbContext verify = CreateContext();
        Operator updated = await verify.Operators.SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(lockedUntil, updated.LockedUntil);
        Assert.True(updated.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts);
        Assert.False(updated.IsLocked);
        Assert.True(updated.IsActive);
        Assert.True(updated.IsAccountEnabled);
    }

    [Fact]
    public async Task OrderedSuccessThenFailures_LocksOnlyAfterTheConfiguredThreshold()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        AuthOperatorRepository repository = new(_db);

        bool recorded = await repository.RecordLoginSuccessAsync(
            _customerId,
            _operatorId,
            now,
            CancellationToken.None);
        Assert.True(recorded);

        for (int attempt = 1; attempt < AuthLockoutDefaults.MaxFailedAttempts; attempt++)
        {
            AuthOperatorRecord? afterFailure = await repository.RecordLoginFailureAsync(
                _customerId,
                _operatorId,
                now.AddSeconds(attempt),
                CancellationToken.None);
            Assert.NotNull(afterFailure);
            Assert.Equal(attempt, afterFailure.FailedLoginAttempts);
            Assert.Null(afterFailure.LockedUntil);
        }

        DateTimeOffset lockAt = now.AddSeconds(AuthLockoutDefaults.MaxFailedAttempts);
        AuthOperatorRecord? locked = await repository.RecordLoginFailureAsync(
            _customerId,
            _operatorId,
            lockAt,
            CancellationToken.None);
        Assert.NotNull(locked);
        Assert.Equal(AuthLockoutDefaults.MaxFailedAttempts, locked.FailedLoginAttempts);
        Assert.Equal(lockAt.Add(AuthLockoutDefaults.LockoutDuration), locked.LockedUntil);
        Assert.Equal(now, locked.LastSuccessfulLoginAt);
        Assert.False(locked.IsLocked);
    }

    [Fact]
    public async Task OrderedLockoutThenSuccess_DoesNotClearAnActiveLock()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        AuthOperatorRepository repository = new(_db);

        for (int attempt = 1; attempt <= AuthLockoutDefaults.MaxFailedAttempts; attempt++)
        {
            await repository.RecordLoginFailureAsync(
                _customerId,
                _operatorId,
                now,
                CancellationToken.None);
        }

        Operator locked = await _db.Operators.AsNoTracking().SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(now.Add(AuthLockoutDefaults.LockoutDuration), locked.LockedUntil);

        bool recorded = await repository.RecordLoginSuccessAsync(
            _customerId,
            _operatorId,
            now.AddSeconds(1),
            CancellationToken.None);
        Assert.False(recorded);

        Operator afterSuccess = await _db.Operators.AsNoTracking().SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(AuthLockoutDefaults.MaxFailedAttempts, afterSuccess.FailedLoginAttempts);
        Assert.Equal(locked.LockedUntil, afterSuccess.LockedUntil);
        Assert.Null(afterSuccess.LastSuccessfulLoginAt);
        Assert.False(afterSuccess.IsLocked);
    }

    [Fact]
    public async Task ActiveLockout_SuccessDoesNotClearMobileOrCoreLockState()
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T12:00:00Z");
        DateTimeOffset lockedUntil = now.AddMinutes(10);
        Operator operatorAccount = await _db.Operators.SingleAsync(item => item.Id == _operatorId);
        operatorAccount.FailedLoginAttempts = AuthLockoutDefaults.MaxFailedAttempts;
        operatorAccount.LockedUntil = lockedUntil;
        operatorAccount.IsLocked = false;
        await _db.SaveChangesAsync();

        await using ClinicDbContext db = CreateContext();
        AuthOperatorRepository repository = new(db);
        bool recorded = await repository.RecordLoginSuccessAsync(
            _customerId,
            _operatorId,
            now,
            CancellationToken.None);

        Assert.False(recorded);
        Operator updated = await db.Operators.AsNoTracking().SingleAsync(item => item.Id == _operatorId);
        Assert.Equal(AuthLockoutDefaults.MaxFailedAttempts, updated.FailedLoginAttempts);
        Assert.Equal(lockedUntil, updated.LockedUntil);
        Assert.Null(updated.LastSuccessfulLoginAt);
        Assert.False(updated.IsLocked);
    }

    private ClinicDbContext CreateContext()
    {
        string connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _dbFilePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            DefaultTimeout = 30,
            ForeignKeys = true
        }.ToString();

        DbContextOptions<ClinicDbContext> options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new ClinicDbContext(options);
    }

    private void SeedOperator(ClinicDbContext db)
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T00:00:00Z");
        Guid personId = Guid.NewGuid();
        string providerId = $"{_customerId:D}@ada";
        Guid roleId = Guid.NewGuid();

        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = _customerId,
            FirstName = "Ada",
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = _customerId,
            PersonId = personId,
            Username = "ada",
            Password = "synthetic-provider-hash",
            RoleId = ProviderRoleIds.Reception,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.Roles.Add(new Role
        {
            Id = roleId,
            CustomerId = _customerId,
            CoreId = "ADM",
            Name = "Administrator",
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.Operators.Add(new Operator
        {
            Id = _operatorId,
            CustomerId = _customerId,
            CoreId = "43",
            ProviderId = providerId,
            Username = "ada",
            Password = "synthetic-hash",
            RoleId = roleId,
            IsActive = true,
            IsAccountEnabled = true,
            IsLocked = false,
            HasExpiry = false,
            FailedLoginAttempts = 0,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.SaveChanges();
    }

    private static void SeedLegacyRoles(ClinicDbContext db)
    {
        if (db.LegacyRoles.Any(role => role.Id == ProviderRoleIds.Reception))
            return;

        db.LegacyRoles.AddRange(
            new LegacyRole
            {
                Id = ProviderRoleIds.Reception,
                Name = "Reception",
                NormalizedName = "RECEPTION",
                SyncScope = MobileSyncScope.FullClinic
            },
            new LegacyRole
            {
                Id = ProviderRoleIds.Provider,
                Name = "Provider",
                NormalizedName = "PROVIDER",
                SyncScope = MobileSyncScope.ProviderPanel
            });
        db.SaveChanges();
    }
}
