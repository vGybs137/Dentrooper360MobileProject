using System.Data;
using Clinic.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;

public static class CoreFirstSyncBulkWriter
{
    public const int CrossTenantIdConflictErrorNumber = 50001;

    /// <summary>
    /// Bulk copy and MERGE timeout. The EF default of 30 seconds is too short for a cold flush of a few thousand wide rows.
    /// </summary>
    public const int BulkCommandTimeoutSeconds = 120;

    /// <summary>
    /// SqlClient starts <see cref="BulkCommandTimeoutSeconds"/> over on every attempt.
    /// A process-wide command retry policy would otherwise replay one failed statement
    /// several times and hold this request's SQL connection for minutes.
    /// </summary>
    private static readonly SqlRetryLogicBaseProvider NoCommandRetry =
        SqlConfigurableRetryFactory.CreateNoneRetryProvider();

    public sealed record Column(string Name, Type ClrType, int? Size = null);

    public static bool CanUseSqlBulkCopy(ClinicDbContext db) => db.Database.IsSqlServer();

    /// <summary>
    /// SQL Server: staging table + SqlBulkCopy + tenant-safe MERGE.
    /// Other providers: assumes callers already attached/mutated EF entities; SaveChanges only.
    /// </summary>
    public static async Task PersistAsync<TEntity>(
        ClinicDbContext db,
        string tableName,
        IReadOnlyList<Column> columns,
        IReadOnlyList<TEntity> rows,
        Func<TEntity, object?[]> valuesSelector,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
            return;

        if (!CanUseSqlBulkCopy(db))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        await UpsertWithSqlBulkCopyAsync(db, tableName, columns, rows, valuesSelector, cancellationToken);

        foreach (TEntity row in rows)
        {
            var entry = db.Entry(row);
            if (entry.State != EntityState.Detached)
                entry.State = EntityState.Detached;
        }
    }

    private static async Task UpsertWithSqlBulkCopyAsync<TEntity>(
        ClinicDbContext db,
        string tableName,
        IReadOnlyList<Column> columns,
        IReadOnlyList<TEntity> rows,
        Func<TEntity, object?[]> valuesSelector,
        CancellationToken cancellationToken)
    {
        EnsureTenantKeyColumns(columns);

        var connection = (SqlConnection)db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await db.Database.OpenConnectionAsync(cancellationToken);

        var transaction = db.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;
        string stagingTable = StagingTableName(tableName);
        bool stagingCreated = false;

        try
        {
            try
            {
                await ExecuteNonQueryAsync(connection, transaction, DropStagingSql(stagingTable), cancellationToken);
                await ExecuteNonQueryAsync(
                    connection,
                    transaction,
                    BuildCreateStagingSql(stagingTable, columns),
                    cancellationToken);
                stagingCreated = true;

                using (var dataTable = ToDataTable(columns, rows, valuesSelector))
                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = stagingTable;
                    bulkCopy.BulkCopyTimeout = BulkCommandTimeoutSeconds;
                    bulkCopy.BatchSize = Math.Max(rows.Count, 1);
                    foreach (Column column in columns)
                        bulkCopy.ColumnMappings.Add(column.Name, column.Name);

                    // Reconnect recovery waits for BulkCopyTimeout, then the copy starts that
                    // timeout over. One linked deadline keeps a failed copy to a single attempt.
                    using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    attempt.CancelAfter(TimeSpan.FromSeconds(BulkCommandTimeoutSeconds));
                    try
                    {
                        await bulkCopy.WriteToServerAsync(dataTable, attempt.Token);
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    {
                        throw new TimeoutException(
                            $"Bulk copy into {tableName} exceeded {BulkCommandTimeoutSeconds} seconds.");
                    }
                }

                await ExecuteNonQueryAsync(
                    connection,
                    transaction,
                    BuildCrossTenantGuardSql(tableName, stagingTable),
                    cancellationToken);
                await ExecuteNonQueryAsync(
                    connection,
                    transaction,
                    BuildMergeSql(tableName, stagingTable, columns),
                    cancellationToken);
                await ExecuteNonQueryAsync(connection, transaction, DropStagingSql(stagingTable), cancellationToken);
                stagingCreated = false;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                throw new InvalidOperationException(
                    $"Bulk upsert into {tableName} failed.",
                    exception);
            }
        }
        finally
        {
            if (stagingCreated)
                await TryDropStagingAsync(connection, transaction, stagingTable, CancellationToken.None);
        }
    }

    /// <summary>
    /// Same name on every flush so CREATE and MERGE text stay in the plan cache.
    /// </summary>
    internal static string StagingTableName(string tableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        if (!tableName.All(character => char.IsAsciiLetterOrDigit(character) || character == '_'))
        {
            throw new ArgumentException(
                "Bulk table name must contain only letters, digits, and underscores.",
                nameof(tableName));
        }

        return $"#stg_{tableName}";
    }

    private static string DropStagingSql(string stagingTable) =>
        $"DROP TABLE IF EXISTS {stagingTable};";

    private static async Task ExecuteNonQueryAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(connection, transaction, sql);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task TryDropStagingAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string stagingTable,
        CancellationToken cancellationToken)
    {
        try
        {
            await ExecuteNonQueryAsync(connection, transaction, DropStagingSql(stagingTable), cancellationToken);
        }
        catch (SqlException)
        {
            // The failing statement may have doomed the transaction. The next flush drops this table before creating it.
        }
    }

    private static SqlCommand CreateCommand(SqlConnection connection, SqlTransaction? transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        ConfigureBulkCommand(command);
        return command;
    }

    /// <summary>
    /// One attempt, then fail. First sync already refuses to replay the transaction;
    /// the statement itself must not be replayed for another full timeout.
    /// </summary>
    internal static void ConfigureBulkCommand(SqlCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.CommandTimeout = BulkCommandTimeoutSeconds;
        command.RetryLogicProvider = NoCommandRetry;
    }

    private static DataTable ToDataTable<TEntity>(
        IReadOnlyList<Column> columns,
        IReadOnlyList<TEntity> rows,
        Func<TEntity, object?[]> valuesSelector)
    {
        var table = new DataTable();
        foreach (Column column in columns)
            table.Columns.Add(column.Name, Nullable.GetUnderlyingType(column.ClrType) ?? column.ClrType);

        foreach (TEntity row in rows)
        {
            object?[] values = valuesSelector(row);
            if (values.Length != columns.Count)
            {
                throw new InvalidOperationException(
                    $"Row value count {values.Length} does not match column count {columns.Count}.");
            }

            object?[] normalized = new object?[values.Length];
            for (int index = 0; index < values.Length; index++)
                normalized[index] = values[index] ?? DBNull.Value;

            table.Rows.Add(normalized);
        }

        return table;
    }

    private static string BuildCreateStagingSql(string stagingTable, IReadOnlyList<Column> columns)
    {
        string columnSql = string.Join(
            ",\n  ",
            columns.Select(column => $"[{column.Name}] {ToSqlType(column)} NULL"));

        return $"""
            CREATE TABLE {stagingTable}
            (
              {columnSql}
            );
            """;
    }

    /// <summary>
    /// Rejects staging rows whose primary key already belongs to a different customer.
    /// Without this, a tenant-scoped "create" can MERGE-match on id alone and overwrite foreign PHI.
    /// </summary>
    internal static string BuildCrossTenantGuardSql(string tableName, string stagingTable)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentException.ThrowIfNullOrWhiteSpace(stagingTable);

        return $"""
            IF EXISTS
            (
              SELECT 1
              FROM {stagingTable} AS S
              INNER JOIN [{tableName}] AS T
                ON T.[id] = S.[id]
               AND T.[customer_id] <> S.[customer_id]
            )
            BEGIN
              THROW {CrossTenantIdConflictErrorNumber}, 'Core bulk upsert rejected one or more rows whose id belongs to another customer.', 1;
            END
            """;
    }

    /// <summary>
    /// Tenant-safe upsert: match on id + customer_id, never rewrite customer_id on update.
    /// </summary>
    internal static string BuildMergeSql(string tableName, string stagingTable, IReadOnlyList<Column> columns)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentException.ThrowIfNullOrWhiteSpace(stagingTable);
        ArgumentNullException.ThrowIfNull(columns);
        EnsureTenantKeyColumns(columns);

        const string keyColumn = "id";
        const string tenantColumn = "customer_id";

        string[] updatable =
        [
            .. columns
                .Select(column => column.Name)
                .Where(name =>
                    !string.Equals(name, keyColumn, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(name, tenantColumn, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(name, "created_at", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(name, "created_by_provider_id", StringComparison.OrdinalIgnoreCase))
        ];

        string updateSet = string.Join(
            ",\n      ",
            updatable.Select(name => $"T.[{name}] = S.[{name}]"));

        string insertColumns = string.Join(", ", columns.Select(column => $"[{column.Name}]"));
        string insertValues = string.Join(", ", columns.Select(column => $"S.[{column.Name}]"));

        return $"""
            MERGE [{tableName}] WITH (HOLDLOCK) AS T
            USING {stagingTable} AS S
            ON T.[{keyColumn}] = S.[{keyColumn}]
             AND T.[{tenantColumn}] = S.[{tenantColumn}]
            WHEN MATCHED THEN UPDATE SET
              {updateSet}
            WHEN NOT MATCHED THEN INSERT ({insertColumns})
            VALUES ({insertValues});
            """;
    }

    private static void EnsureTenantKeyColumns(IReadOnlyList<Column> columns)
    {
        bool hasId = columns.Any(column =>
            string.Equals(column.Name, "id", StringComparison.OrdinalIgnoreCase));
        bool hasCustomerId = columns.Any(column =>
            string.Equals(column.Name, "customer_id", StringComparison.OrdinalIgnoreCase));

        if (!hasId || !hasCustomerId)
        {
            throw new InvalidOperationException(
                "Bulk upsert requires both 'id' and 'customer_id' columns for tenant-safe MERGE.");
        }
    }

    private static string ToSqlType(Column column)
    {
        Type type = Nullable.GetUnderlyingType(column.ClrType) ?? column.ClrType;

        if (type == typeof(string))
            return $"nvarchar({(column.Size is > 0 ? column.Size.Value.ToString() : "max")})";
        if (type == typeof(Guid))
            return "uniqueidentifier";
        if (type == typeof(bool))
            return "bit";
        if (type == typeof(byte))
            return "tinyint";
        if (type == typeof(short))
            return "smallint";
        if (type == typeof(int))
            return "int";
        if (type == typeof(long))
            return "bigint";
        if (type == typeof(decimal))
            return "decimal(18, 4)";
        if (type == typeof(double))
            return "float";
        if (type == typeof(float))
            return "real";
        if (type == typeof(DateTime))
            return "datetime2";
        if (type == typeof(DateTimeOffset))
            return "datetimeoffset";
        if (type == typeof(DateOnly))
            return "date";
        if (type == typeof(TimeOnly) || type == typeof(TimeSpan))
            return "time";
        if (type == typeof(byte[]))
            return "varbinary(max)";

        throw new NotSupportedException($"No SQL type mapping for CLR type '{type.FullName}'.");
    }
}
