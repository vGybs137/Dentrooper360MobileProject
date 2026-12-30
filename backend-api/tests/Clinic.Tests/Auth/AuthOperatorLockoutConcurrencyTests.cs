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
        Assert.False(operatorAccount.IsLocked);
        Assert.True(operatorAccount.IsActive);
        Assert.True(operatorAccount.IsAccountEnabled);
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
