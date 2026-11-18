using System.Data;
using Clinic.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;

public static class CoreFirstSyncBulkWriter
{
    public sealed record Column(string Name, Type ClrType, int? Size = null);

    public static bool CanUseSqlBulkCopy(ClinicDbContext db) => db.Database.IsSqlServer();

    /// <summary>
    /// SQL Server: staging table + SqlBulkCopy + MERGE.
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
        var connection = (SqlConnection)db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await db.Database.OpenConnectionAsync(cancellationToken);

        var transaction = db.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;
        string stagingTable = $"#stg_{tableName}_{Guid.NewGuid():N}";

        await using (var createCommand = CreateCommand(
                         connection,
                         transaction,
                         BuildCreateStagingSql(stagingTable, columns)))
        {
            await createCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        using (var dataTable = ToDataTable(columns, rows, valuesSelector))
        using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
        {
            bulkCopy.DestinationTableName = stagingTable;
            bulkCopy.BatchSize = Math.Max(rows.Count, 1);
            foreach (Column column in columns)
                bulkCopy.ColumnMappings.Add(column.Name, column.Name);

            await bulkCopy.WriteToServerAsync(dataTable, cancellationToken);
        }

        await using (var mergeCommand = CreateCommand(
                         connection,
                         transaction,
                         BuildMergeSql(tableName, stagingTable, columns)))
        {
            await mergeCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var dropCommand = CreateCommand(
                         connection,
                         transaction,
                         $"DROP TABLE {stagingTable};"))
        {
            await dropCommand.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static SqlCommand CreateCommand(SqlConnection connection, SqlTransaction? transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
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

    private static string BuildMergeSql(string tableName, string stagingTable, IReadOnlyList<Column> columns)
    {
        const string keyColumn = "id";
        string[] updatable =
        [
            .. columns
                .Select(column => column.Name)
                .Where(name =>
                    !string.Equals(name, keyColumn, StringComparison.OrdinalIgnoreCase) &&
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
            WHEN MATCHED THEN UPDATE SET
              {updateSet}
            WHEN NOT MATCHED THEN INSERT ({insertColumns})
            VALUES ({insertValues});
            """;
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
