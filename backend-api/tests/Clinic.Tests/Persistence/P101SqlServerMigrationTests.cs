using Clinic.Domain.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Tests.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Isolated SQL Server verification for the P1-01 schema migration.
/// Never uses the development DefaultConnection or any Core catalog.
/// Creates and drops a unique synthetic catalog
/// Dentrooper360_P101MigrationTest_&lt;32hex&gt; only when opted in.
/// </summary>
public sealed class P101SqlServerMigrationTests
{
    private const string PreviousMigrationId = "20261223202456_RefactorAuthenticationPhase1Sessions";
    private const string EphemeralCatalogPrefix = "Dentrooper360_P101MigrationTest_";

    [P101SqlServerMigrationFact]
    public async Task FreshSchema_CreatesDomainTablesRenameConstraintsAndIndexes()
    {
        await using P101SqlServerMigrationDatabase database = await P101SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync();

        await AssertCurrentP101SchemaAsync(database.ConnectionString);
        Assert.Contains(
            await db.LegacyRoles.Select(role => role.Id).ToListAsync(),
            id => id == ProviderRoleIds.Admin);
    }

    [P101SqlServerMigrationFact]
    public async Task UpgradeFromPreviousSchema_PreservesLegacyRolesAndAddsDomainTables()
    {
        await using P101SqlServerMigrationDatabase database = await P101SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync(PreviousMigrationId);
        Assert.True(await TableExistsAsync(database.ConnectionString, "roles"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "legacy_roles"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "operators"));
        Assert.True(await ScalarExistsAsync(
            database.ConnectionString,
            "SELECT 1 FROM roles WHERE id = @id",
            new SqlParameter("@id", ProviderRoleIds.Admin)));

        await db.Database.MigrateAsync();

        await AssertCurrentP101SchemaAsync(database.ConnectionString);
        Assert.True(await ScalarExistsAsync(
            database.ConnectionString,
            "SELECT 1 FROM legacy_roles WHERE id = @id",
            new SqlParameter("@id", ProviderRoleIds.Admin)));
        Assert.True(await ScalarExistsAsync(
            database.ConnectionString,
            """
            SELECT 1
            FROM providers p
            INNER JOIN legacy_roles r ON r.id = p.role_id
            WHERE r.id = @id
            """,
            new SqlParameter("@id", ProviderRoleIds.Admin)));
    }

    [P101SqlServerMigrationFact]
    public async Task RollbackToPreviousSchema_RestoresGenericRolesTable()
    {
        await using P101SqlServerMigrationDatabase database = await P101SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync();
        await AssertCurrentP101SchemaAsync(database.ConnectionString);

        await db.Database.MigrateAsync(PreviousMigrationId);

        Assert.True(await TableExistsAsync(database.ConnectionString, "roles"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "legacy_roles"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "operators"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "role_permissions"));
        Assert.True(await ScalarExistsAsync(
            database.ConnectionString,
            "SELECT 1 FROM roles WHERE id = @id",
            new SqlParameter("@id", ProviderRoleIds.Admin)));
        Assert.True(await ConstraintExistsAsync(database.ConnectionString, "FK_providers_role"));
        Assert.True(await ScalarExistsAsync(
            database.ConnectionString,
            """
            SELECT 1
            FROM sys.foreign_keys fk
            INNER JOIN sys.tables child ON child.object_id = fk.parent_object_id
            INNER JOIN sys.tables parent ON parent.object_id = fk.referenced_object_id
            WHERE fk.name = N'FK_providers_role'
              AND child.name = N'providers'
              AND parent.name = N'roles'
            """));
    }

    private static async Task AssertCurrentP101SchemaAsync(string connectionString)
    {
        Assert.True(await TableExistsAsync(connectionString, "legacy_roles"));
        Assert.True(await TableExistsAsync(connectionString, "roles"));
        Assert.True(await TableExistsAsync(connectionString, "operators"));
        Assert.True(await TableExistsAsync(connectionString, "role_permissions"));
        Assert.True(await ColumnExistsAsync(connectionString, "roles", "name"));
        Assert.True(await ColumnExistsAsync(connectionString, "roles", "description"));
        Assert.True(await ColumnExistsAsync(connectionString, "roles", "core_id"));
        Assert.True(await ConstraintExistsAsync(connectionString, "AK_providers_customer_id_id"));
        Assert.True(await ConstraintExistsAsync(connectionString, "AK_roles_customer_id_id"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_operators_role_tenant"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_operators_provider_tenant"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_role_permissions_role_tenant"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_providers_role"));
        Assert.True(await IndexExistsAsync(connectionString, "operators", "UX_operators_customer_id_core_id", unique: true));
        Assert.True(await IndexExistsAsync(connectionString, "operators", "IX_operators_customer_id_username", unique: false));
        Assert.True(await IndexExistsAsync(connectionString, "roles", "UX_roles_customer_id_core_id", unique: true));
        Assert.True(await IndexExistsAsync(
            connectionString,
            "role_permissions",
            "UX_role_permissions_customer_role_key_context",
            unique: true));
        Assert.True(await ScalarExistsAsync(
            connectionString,
            """
            SELECT 1
            FROM sys.foreign_keys fk
            INNER JOIN sys.tables child ON child.object_id = fk.parent_object_id
            INNER JOIN sys.tables parent ON parent.object_id = fk.referenced_object_id
            WHERE fk.name = N'FK_providers_role'
              AND child.name = N'providers'
              AND parent.name = N'legacy_roles'
            """));
        Assert.False(await IndexExistsAsync(connectionString, "operators", "UX_operators_customer_id_username", unique: true));
    }

    private static async Task<bool> TableExistsAsync(string connectionString, string tableName)
    {
        return await ScalarExistsAsync(
            connectionString,
            "SELECT 1 FROM sys.tables WHERE name = @name",
            new SqlParameter("@name", tableName));
    }

    private static async Task<bool> ColumnExistsAsync(string connectionString, string tableName, string columnName)
    {
        return await ScalarExistsAsync(
            connectionString,
            """
            SELECT 1
            FROM sys.columns c
            INNER JOIN sys.tables t ON t.object_id = c.object_id
            WHERE t.name = @table AND c.name = @column
            """,
            new SqlParameter("@table", tableName),
            new SqlParameter("@column", columnName));
    }

    private static async Task<bool> ConstraintExistsAsync(string connectionString, string constraintName)
    {
        return await ScalarExistsAsync(
            connectionString,
            """
            SELECT 1 FROM sys.foreign_keys WHERE name = @name
            UNION ALL
            SELECT 1 FROM sys.key_constraints WHERE name = @name
            """,
            new SqlParameter("@name", constraintName));
    }

    private static async Task<bool> IndexExistsAsync(
        string connectionString,
        string tableName,
        string indexName,
        bool unique)
    {
        return await ScalarExistsAsync(
            connectionString,
            """
            SELECT 1
            FROM sys.indexes i
            INNER JOIN sys.tables t ON t.object_id = i.object_id
            WHERE t.name = @table AND i.name = @index AND i.is_unique = @unique
            """,
            new SqlParameter("@table", tableName),
            new SqlParameter("@index", indexName),
            new SqlParameter("@unique", unique));
    }

    private static async Task<bool> ScalarExistsAsync(
        string connectionString,
        string sql,
        params SqlParameter[] parameters)
    {
        await using SqlConnection connection = new(connectionString);
        await connection.OpenAsync();
        await using SqlCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        object? result = await command.ExecuteScalarAsync();
        return result is not null && result is not DBNull;
    }

    private sealed class P101SqlServerMigrationDatabase : IAsyncDisposable
    {
        private readonly string _serverConnectionString;

        private P101SqlServerMigrationDatabase(
            string databaseName,
            string serverConnectionString,
            string connectionString)
        {
            DatabaseName = databaseName;
            _serverConnectionString = serverConnectionString;
            ConnectionString = connectionString;
        }

        public string DatabaseName { get; }

        public string ConnectionString { get; }

        public static Task<P101SqlServerMigrationDatabase> CreateAsync()
        {
            string databaseName = $"{EphemeralCatalogPrefix}{Guid.NewGuid():N}";
            EnsureEphemeralDatabaseName(databaseName);

            string serverHost = Environment.GetEnvironmentVariable("CLINIC_AUTH_TEST_SQL_SERVER") ?? "localhost";
            SqlConnectionStringBuilder masterBuilder = new()
            {
                DataSource = serverHost,
                InitialCatalog = "master",
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 15
            };

            SqlConnectionStringBuilder testDbBuilder = new(masterBuilder.ConnectionString)
            {
                InitialCatalog = databaseName,
                MultipleActiveResultSets = false
            };

            return Task.FromResult(new P101SqlServerMigrationDatabase(
                databaseName,
                masterBuilder.ConnectionString,
                testDbBuilder.ConnectionString));
        }

        public ClinicDbContext CreateContext()
        {
            EnsureEphemeralDatabaseName(DatabaseName);
            DbContextOptions<ClinicDbContext> options = new DbContextOptionsBuilder<ClinicDbContext>()
                .UseSqlServer(ConnectionString)
                .Options;
            return new ClinicDbContext(options);
        }

        public async ValueTask DisposeAsync()
        {
            EnsureEphemeralDatabaseName(DatabaseName);
            SqlConnection.ClearAllPools();

            await using SqlConnection connection = new(_serverConnectionString);
            await connection.OpenAsync();
            await using SqlCommand command = connection.CreateCommand();
            command.CommandText = $"""
                IF DB_ID(N'{DatabaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{DatabaseName}];
                END
                """;
            await command.ExecuteNonQueryAsync();
        }

        private static void EnsureEphemeralDatabaseName(string databaseName)
        {
            bool valid = !string.IsNullOrWhiteSpace(databaseName)
                && databaseName.StartsWith(EphemeralCatalogPrefix, StringComparison.Ordinal)
                && databaseName.Length == EphemeralCatalogPrefix.Length + 32
                && databaseName[EphemeralCatalogPrefix.Length..].All(Uri.IsHexDigit);

            if (!valid)
            {
                throw new InvalidOperationException(
                    $"Refusing to run SQL Server P1-01 migration test against non-ephemeral catalog '{databaseName}'.");
            }
        }
    }
}
