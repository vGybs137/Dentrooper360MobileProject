using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clinic.Tests.Persistence;

public sealed class OperatorRoleIsolationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ClinicDbContext _db;

    public OperatorRoleIsolationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        using (SqliteCommand command = _connection.CreateCommand())
        {
            command.CommandText = "PRAGMA foreign_keys = ON;";
            command.ExecuteNonQuery();
        }

        DbContextOptions<ClinicDbContext> options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new ClinicDbContext(options);
        _db.Database.EnsureCreated();
        SeedLegacyRoles(_db);
    }

    [Fact]
    public async Task TwoCustomers_CanStoreOperator43AndRoleAdmIndependently()
    {
        Guid customerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid customerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        Role roleA = AddRole(customerA, "ADM", "Administrator A", "Clinic A admin role");
        Role roleB = AddRole(customerB, "ADM", "Administrator B", "Clinic B admin role");
        Provider providerA = AddProvider(customerA, "43", "opera");
        Provider providerB = AddProvider(customerB, "43", "operb");

        AddPermission(customerA, roleA.Id, "Payment_List", "frmMain", isAllowed: true);
        AddPermission(customerB, roleB.Id, "Payment_List", "frmMain", isAllowed: false);
        AddOperator(customerA, "43", "opera", roleA.Id, providerA.Id);
        AddOperator(customerB, "43", "operb", roleB.Id, providerB.Id);
        await _db.SaveChangesAsync();

        Assert.Equal(2, await _db.Operators.CountAsync(item => item.CoreId == "43"));
        Assert.Equal(2, await _db.Roles.CountAsync(item => item.CoreId == "ADM"));
        Assert.Equal("Administrator A", (await _db.Roles.SingleAsync(item => item.CustomerId == customerA)).Name);
        Assert.Equal("Administrator B", (await _db.Roles.SingleAsync(item => item.CustomerId == customerB)).Name);
        Assert.Equal("Clinic A admin role", (await _db.Roles.SingleAsync(item => item.CustomerId == customerA)).Description);
        Assert.Equal("Clinic B admin role", (await _db.Roles.SingleAsync(item => item.CustomerId == customerB)).Description);
        Assert.True((await _db.RolePermissions.SingleAsync(item => item.CustomerId == customerA)).IsAllowed);
        Assert.False((await _db.RolePermissions.SingleAsync(item => item.CustomerId == customerB)).IsAllowed);
        Assert.NotEqual(
            (await _db.Operators.SingleAsync(item => item.CustomerId == customerA)).Id,
            (await _db.Operators.SingleAsync(item => item.CustomerId == customerB)).Id);
    }

    [Fact]
    public async Task DuplicateOperatorCoreId_SameCustomer_IsRejected()
    {
        Guid customerId = Guid.NewGuid();
        Role role = AddRole(customerId, "ADM");
        AddOperator(customerId, "43", "first", role.Id, providerId: null);
        await _db.SaveChangesAsync();

        AddOperator(customerId, "43", "second", role.Id, providerId: null);
        await AssertConstraintViolationAsync();
    }

    [Fact]
    public async Task DuplicateRoleCoreId_SameCustomer_IsRejected()
    {
        Guid customerId = Guid.NewGuid();
        AddRole(customerId, "ADM");
        await _db.SaveChangesAsync();

        AddRole(customerId, "ADM");
        await AssertConstraintViolationAsync();
    }

    [Fact]
    public async Task DuplicatePermission_SameRoleKeyAndContext_IsRejected()
    {
        Guid customerId = Guid.NewGuid();
        Role role = AddRole(customerId, "ADM");
        AddPermission(customerId, role.Id, "Patient_List", "frmMain", isAllowed: true);
        await _db.SaveChangesAsync();

        AddPermission(customerId, role.Id, "Patient_List", "frmMain", isAllowed: false);
        await AssertConstraintViolationAsync();
    }

    [Fact]
    public async Task Permission_SameKeyDifferentContext_IsAllowed()
    {
        Guid customerId = Guid.NewGuid();
        Role role = AddRole(customerId, "ADM");
        AddPermission(customerId, role.Id, "Deleted", "frmMain", isAllowed: true);
        AddPermission(customerId, role.Id, "Deleted", "frmSchedule", isAllowed: false);
        await _db.SaveChangesAsync();

        Assert.Equal(2, await _db.RolePermissions.CountAsync());
    }

    [Fact]
    public async Task Operator_CannotLinkToProviderFromAnotherCustomer()
    {
        Guid customerA = Guid.NewGuid();
        Guid customerB = Guid.NewGuid();
        Role roleA = AddRole(customerA, "ADM");
        AddRole(customerB, "ADM");
        Provider providerB = AddProvider(customerB, "7", "other");
        await _db.SaveChangesAsync();

        AddOperator(customerA, "43", "cross", roleA.Id, providerB.Id);
        await AssertConstraintViolationAsync();
    }

    [Fact]
    public async Task Operator_CannotAssignRoleFromAnotherCustomer()
    {
        Guid customerA = Guid.NewGuid();
        Guid customerB = Guid.NewGuid();
        AddRole(customerA, "ADM");
        Role roleB = AddRole(customerB, "ADM");
        await _db.SaveChangesAsync();

        AddOperator(customerA, "43", "cross", roleB.Id, providerId: null);
        await AssertConstraintViolationAsync();
    }

    [Fact]
    public async Task Permission_CannotLinkToRoleFromAnotherCustomer()
    {
        Guid customerA = Guid.NewGuid();
        Guid customerB = Guid.NewGuid();
        AddRole(customerA, "ADM");
        Role roleB = AddRole(customerB, "ADM");
        await _db.SaveChangesAsync();

        AddPermission(customerA, roleB.Id, "Patient_List", "frmMain", isAllowed: true);
        await AssertConstraintViolationAsync();
    }

    [Fact]
    public async Task TwoOperators_MayShareOneProvider_AndProviderMayHaveNoLogin()
    {
        Guid customerId = Guid.NewGuid();
        Role role = AddRole(customerId, "SEC");
        Provider shared = AddProvider(customerId, "12", "shared");
        Provider unlinked = AddProvider(customerId, "13", "nologin");
        AddOperator(customerId, "1", "recep1", role.Id, shared.Id);
        AddOperator(customerId, "2", "recep2", role.Id, shared.Id);
        await _db.SaveChangesAsync();

        Assert.Equal(2, await _db.Operators.CountAsync(item => item.ProviderId == shared.Id));
        Assert.Equal(0, await _db.Operators.CountAsync(item => item.ProviderId == unlinked.Id));
        Assert.Equal("12", (await _db.Providers.SingleAsync(item => item.Id == shared.Id)).CoreId);
    }

    [Fact]
    public async Task LegacyProviderLoginFieldsAndGenericRoles_RemainIntact()
    {
        Assert.True(await _db.LegacyRoles.AnyAsync(role => role.Id == ProviderRoleIds.Admin));
        Provider server = await _db.Providers.SingleAsync(provider => provider.Username == "server");
        Assert.Equal(ProviderRoleIds.Admin, server.RoleId);
        Assert.False(string.IsNullOrWhiteSpace(server.Password));
        Assert.Equal("legacy_roles", _db.Model.FindEntityType(typeof(LegacyRole))!.GetTableName());
        Assert.Equal("roles", _db.Model.FindEntityType(typeof(Role))!.GetTableName());
        Assert.Equal("role_permissions", _db.Model.FindEntityType(typeof(RolePermission))!.GetTableName());
        Assert.Equal("operators", _db.Model.FindEntityType(typeof(Operator))!.GetTableName());
    }

    [Fact]
    public async Task TwoCustomers_CanStoreIndependentRoleNameAndDescription()
    {
        Guid customerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid customerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        Role roleA = AddRole(customerA, "ADM", "Clinic A Admin", "Tenant A description");
        Role roleB = AddRole(customerB, "ADM", "Clinic B Admin", "Tenant B description");
        await _db.SaveChangesAsync();

        Role storedA = await _db.Roles.SingleAsync(item => item.Id == roleA.Id);
        Role storedB = await _db.Roles.SingleAsync(item => item.Id == roleB.Id);
        Assert.Equal("Clinic A Admin", storedA.Name);
        Assert.Equal("Tenant A description", storedA.Description);
        Assert.Equal("Clinic B Admin", storedB.Name);
        Assert.Equal("Tenant B description", storedB.Description);
    }

    [Fact]
    public async Task DuplicateOperatorUsername_SameCustomer_IsAllowedUntilAuthSemanticsAreConfirmed()
    {
        Guid customerId = Guid.NewGuid();
        Role role = AddRole(customerId, "ADM");
        AddOperator(customerId, "43", "shared-login", role.Id, providerId: null);
        AddOperator(customerId, "44", "shared-login", role.Id, providerId: null);
        await _db.SaveChangesAsync();

        Assert.Equal(2, await _db.Operators.CountAsync(item => item.CustomerId == customerId && item.Username == "shared-login"));

        Microsoft.EntityFrameworkCore.Metadata.IIndex usernameIndex = _db.Model
            .FindEntityType(typeof(Operator))!
            .GetIndexes()
            .Single(index => index.GetDatabaseName() == "IX_operators_customer_id_username");
        Assert.False(usernameIndex.IsUnique);
        Assert.Equal(["CustomerId", "Username"], usernameIndex.Properties.Select(property => property.Name).ToArray());
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task AssertConstraintViolationAsync()
    {
        Exception exception = await Assert.ThrowsAnyAsync<Exception>(() => _db.SaveChangesAsync());
        Assert.True(
            exception is DbUpdateException or SqliteException,
            $"Expected a database constraint failure, got {exception.GetType().Name}: {exception.Message}");
    }

    private Role AddRole(Guid customerId, string coreId, string? name = null, string? description = null)
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T00:00:00Z");
        Role role = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CoreId = coreId,
            Name = name,
            Description = description,
            LastSyncedAt = now,
            LastModifiedAt = now
        };
        _db.Roles.Add(role);
        return role;
    }

    private RolePermission AddPermission(
        Guid customerId,
        Guid roleId,
        string permissionKey,
        string permissionContext,
        bool? isAllowed)
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T00:00:00Z");
        RolePermission permission = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            RoleId = roleId,
            PermissionKey = permissionKey,
            PermissionContext = permissionContext,
            IsAllowed = isAllowed,
            LastSyncedAt = now,
            LastModifiedAt = now
        };
        _db.RolePermissions.Add(permission);
        return permission;
    }

    private Operator AddOperator(
        Guid customerId,
        string coreId,
        string username,
        Guid roleId,
        string? providerId)
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T00:00:00Z");
        Operator operatorAccount = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CoreId = coreId,
            Username = username,
            Password = "synthetic-hash",
            RoleId = roleId,
            ProviderId = providerId,
            CanManageAllLocations = false,
            CanManageProviderLocations = false,
            IsActive = true,
            IsAccountEnabled = true,
            IsLocked = false,
            HasExpiry = false,
            LastSyncedAt = now,
            LastModifiedAt = now
        };
        _db.Operators.Add(operatorAccount);
        return operatorAccount;
    }

    private Provider AddProvider(Guid customerId, string coreId, string username)
    {
        DateTimeOffset now = DateTimeOffset.Parse("2026-12-30T00:00:00Z");
        Person person = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CoreId = coreId,
            FirstName = username,
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        };
        Provider provider = new()
        {
            Id = $"{customerId:D}@{coreId}",
            CustomerId = customerId,
            CoreId = coreId,
            PersonId = person.Id,
            Username = username,
            Password = "synthetic-provider-hash",
            RoleId = ProviderRoleIds.Provider,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        };
        _db.Persons.Add(person);
        _db.Providers.Add(provider);
        return provider;
    }

    private static void SeedLegacyRoles(ClinicDbContext db)
    {
        if (db.LegacyRoles.Any(role => role.Id == ProviderRoleIds.Provider))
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
                Id = ProviderRoleIds.Admit,
                Name = "Admit",
                NormalizedName = "ADMIT",
                SyncScope = MobileSyncScope.FullClinic
            },
            new LegacyRole
            {
                Id = ProviderRoleIds.Admin,
                Name = "Admin",
                NormalizedName = "ADMIN",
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
