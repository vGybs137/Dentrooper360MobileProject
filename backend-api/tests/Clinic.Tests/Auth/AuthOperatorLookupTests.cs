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

public sealed class AuthOperatorLookupTests : IDisposable
{
    private readonly string _dbFilePath = Path.Combine(
        Path.GetTempPath(),
        $"dentrooper360-operator-lookup-{Guid.NewGuid():N}.db");
    private readonly ClinicDbContext _db;
    private readonly Guid _customerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private readonly Guid _customerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private readonly Guid _operatorA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly Guid _operatorB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public AuthOperatorLookupTests()
    {
        _db = CreateContext();
        _db.Database.EnsureCreated();
        SeedLegacyRoles(_db);
        SeedOperator(_db, _customerA, _operatorA, "ada", "43");
        SeedOperator(_db, _customerB, _operatorB, "ada", "43");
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
    public async Task FindByCustomerAndUsername_IsCaseInsensitiveAndTenantScoped()
    {
        AuthOperatorRepository repository = new(_db);

        AuthOperatorLookupResult match = await repository.FindByCustomerAndUsernameAsync(
            _customerA,
            "ADA",
            CancellationToken.None);

        Assert.False(match.IsAmbiguous);
        Assert.NotNull(match.Operator);
        Assert.Equal(_operatorA, match.Operator.Id);
        Assert.Equal(_customerA, match.Operator.CustomerId);
    }

    [Fact]
    public async Task FindByCustomerAndUsername_DuplicateUsernamesFailClosed()
    {
        SeedOperator(_db, _customerA, Guid.NewGuid(), "ADA", "44");
        SeedOperator(_db, _customerA, Guid.NewGuid(), "Ada", "45");

        AuthOperatorRepository repository = new(_db);
        AuthOperatorLookupResult result = await repository.FindByCustomerAndUsernameAsync(
            _customerA,
            "ada",
            CancellationToken.None);

        Assert.True(result.IsAmbiguous);
        Assert.Null(result.Operator);
    }

    [Fact]
    public async Task FindByCustomerAndUsername_SameUsernameInAnotherCustomer_DoesNotReturnForeignOperator()
    {
        AuthOperatorRepository repository = new(_db);

        AuthOperatorLookupResult result = await repository.FindByCustomerAndUsernameAsync(
            _customerA,
            "ada",
            CancellationToken.None);

        Assert.False(result.IsAmbiguous);
        Assert.Equal(_operatorA, result.Operator!.Id);
        Assert.NotEqual(_operatorB, result.Operator.Id);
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

    private static void SeedOperator(
        ClinicDbContext db,
        Guid customerId,
        Guid operatorId,
        string username,
        string coreId)
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T00:00:00Z");
        Guid personId = Guid.NewGuid();
        string providerId = $"{customerId:D}@{coreId}";
        Role? existingRole = db.Roles.Local.FirstOrDefault(role =>
            role.CustomerId == customerId && role.CoreId == "ADM")
            ?? db.Roles.FirstOrDefault(role =>
                role.CustomerId == customerId && role.CoreId == "ADM");
        Guid roleId = existingRole?.Id ?? Guid.NewGuid();

        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = customerId,
            FirstName = "Ada",
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = customerId,
            PersonId = personId,
            Username = username,
            Password = "synthetic-provider-hash",
            RoleId = ProviderRoleIds.Reception,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });
        if (existingRole is null)
        {
            db.Roles.Add(new Role
            {
                Id = roleId,
                CustomerId = customerId,
                CoreId = "ADM",
                Name = "Administrator",
                LastSyncedAt = now,
                LastModifiedAt = now
            });
        }
        db.Operators.Add(new Operator
        {
            Id = operatorId,
            CustomerId = customerId,
            CoreId = coreId,
            ProviderId = providerId,
            Username = username,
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
