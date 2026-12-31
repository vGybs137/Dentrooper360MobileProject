using Clinic.Infrastructure.Persistence;
using Clinic.Tests.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Isolated SQL Server verification for the P1-03 operator-session migration.
/// Never uses the development DefaultConnection or any Core catalog.
/// Creates and drops a unique synthetic catalog
/// Dentrooper360_P103MigrationTest_&lt;32hex&gt; only when opted in.
/// </summary>
public sealed class P103SqlServerMigrationTests
{
    private const string PreviousMigrationId = "20261231041717_AddAuthAuditOperatorId";
    private const string CurrentMigrationId = "20261231054500_HardenOperatorSessionTenantRelationships";
    private const string OperatorSessionMigrationId = "20261231045321_RenameProviderSessionsToOperatorSessions";
    private const string EphemeralCatalogPrefix = "Dentrooper360_P103MigrationTest_";

    [P103SqlServerMigrationFact]
    public async Task FreshSchema_CreatesOperatorSessionsWithRequiredOperatorId()
    {
        await using P103SqlServerMigrationDatabase database = await P103SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync();

        await AssertCurrentP103SchemaAsync(database.ConnectionString);
    }

    [P103SqlServerMigrationFact]
    public async Task UpgradeFromPreviousSchema_RenamesProviderSessionsAndRequiresOperatorId()
    {
        await using P103SqlServerMigrationDatabase database = await P103SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync(PreviousMigrationId);
        Assert.True(await TableExistsAsync(database.ConnectionString, "provider_sessions"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "operator_sessions"));
        Assert.True(await ColumnIsNullableAsync(database.ConnectionString, "provider_sessions", "operator_id"));

        await db.Database.MigrateAsync();

        await AssertCurrentP103SchemaAsync(database.ConnectionString);
        Assert.False(await ColumnIsNullableAsync(database.ConnectionString, "operator_sessions", "operator_id"));
    }

    [P103SqlServerMigrationFact]
    public async Task RollbackTenantRelationshipMigration_RestoresIdOnlyProviderAndPairingKeys()
    {
        await using P103SqlServerMigrationDatabase database = await P103SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync();
        await AssertCurrentP103SchemaAsync(database.ConnectionString);

        await db.Database.MigrateAsync(OperatorSessionMigrationId);

        Assert.True(await ConstraintExistsAsync(database.ConnectionString, "FK_operator_sessions_provider"));
        Assert.True(await ConstraintExistsAsync(database.ConnectionString, "FK_operator_sessions_device_pairings"));
        Assert.False(await ConstraintExistsAsync(database.ConnectionString, "FK_operator_sessions_provider_tenant"));
        Assert.False(await ConstraintExistsAsync(database.ConnectionString, "FK_operator_sessions_pairing_tenant_device"));
        _ = CurrentMigrationId;
    }

    [P103SqlServerMigrationFact]
    public async Task RollbackToPreviousSchema_RestoresProviderSessionsWithNullableOperatorId()
    {
        await using P103SqlServerMigrationDatabase database = await P103SqlServerMigrationDatabase.CreateAsync();
        await using ClinicDbContext db = database.CreateContext();

        await db.Database.MigrateAsync();
        await AssertCurrentP103SchemaAsync(database.ConnectionString);

        await db.Database.MigrateAsync(PreviousMigrationId);

        Assert.True(await TableExistsAsync(database.ConnectionString, "provider_sessions"));
        Assert.False(await TableExistsAsync(database.ConnectionString, "operator_sessions"));
        Assert.True(await ColumnIsNullableAsync(database.ConnectionString, "provider_sessions", "operator_id"));
        Assert.True(await ConstraintExistsAsync(database.ConnectionString, "PK_provider_sessions"));
        Assert.True(await ConstraintExistsAsync(database.ConnectionString, "FK_provider_sessions_operator_tenant"));
    }

    private static async Task AssertCurrentP103SchemaAsync(string connectionString)
    {
        Assert.True(await TableExistsAsync(connectionString, "operator_sessions"));
        Assert.False(await TableExistsAsync(connectionString, "provider_sessions"));
        Assert.True(await ConstraintExistsAsync(connectionString, "PK_operator_sessions"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_operator_sessions_operator_tenant"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_operator_sessions_provider_tenant"));
        Assert.True(await ConstraintExistsAsync(connectionString, "FK_operator_sessions_pairing_tenant_device"));
        Assert.True(await ConstraintExistsAsync(connectionString, "AK_device_pairings_id_principal_customer_id_device_id"));
        Assert.True(await ConstraintExistsAsync(connectionString, "CK_device_pairings_principal_customer_id"));
        Assert.False(await ColumnIsNullableAsync(connectionString, "device_pairings", "principal_customer_id"));
        Assert.True(await ConstraintExistsAsync(connectionString, "CK_operator_sessions_operator_id_not_empty"));
        Assert.True(await IndexExistsAsync(connectionString, "operator_sessions", "UX_operator_sessions_credential_hash", unique: true));
        Assert.True(await IndexExistsAsync(
            connectionString,
            "operator_sessions",
            "IX_operator_sessions_customer_operator_revoked_at",
            unique: false));
        Assert.False(await ColumnIsNullableAsync(connectionString, "operator_sessions", "operator_id"));
        _ = CurrentMigrationId;
    }

    private static async Task<bool> TableExistsAsync(string connectionString, string tableName) =>
        await ScalarExistsAsync(
            connectionString,
            "SELECT 1 FROM sys.tables WHERE name = @name",
            new SqlParameter("@name", tableName));

    private static async Task<bool> ColumnIsNullableAsync(
        string connectionString,
        string tableName,
        string columnName) =>
        await ScalarExistsAsync(
            connectionString,
            """
            SELECT 1
            FROM sys.columns c
            INNER JOIN sys.tables t ON t.object_id = c.object_id
            WHERE t.name = @table AND c.name = @column AND c.is_nullable = 1
            """,
            new SqlParameter("@table", tableName),
            new SqlParameter("@column", columnName));

    private static async Task<bool> ConstraintExistsAsync(string connectionString, string constraintName) =>
        await ScalarExistsAsync(
            connectionString,
            """
            SELECT 1 FROM sys.foreign_keys WHERE name = @name
            UNION ALL
            SELECT 1 FROM sys.key_constraints WHERE name = @name
            UNION ALL
            SELECT 1 FROM sys.check_constraints WHERE name = @name
            """,
            new SqlParameter("@name", constraintName));

    private static async Task<bool> IndexExistsAsync(
        string connectionString,
        string tableName,
        string indexName,
        bool unique) =>
        await ScalarExistsAsync(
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

    private sealed class P103SqlServerMigrationDatabase : IAsyncDisposable
    {
        private readonly string _serverConnectionString;

        private P103SqlServerMigrationDatabase(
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

        public static Task<P103SqlServerMigrationDatabase> CreateAsync()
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

            return Task.FromResult(new P103SqlServerMigrationDatabase(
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
                    "P1-03 SQL Server migration tests may use only ephemeral Dentrooper360_P103MigrationTest_ catalogs.");
            }
        }
    }
}
