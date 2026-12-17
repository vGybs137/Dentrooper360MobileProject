using System.Data;
using System.Globalization;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Sql;

public sealed class SqlCoreFirstSyncTableHandler(
    ICoreDatabase database,
    string tableName,
    string procedureName) : ICoreFirstSyncTableHandler
{
    private static readonly JsonSerializerOptions PayloadJsonOptions = new()
    {
        PropertyNamingPolicy = null,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public string TableName { get; } = tableName;

    public string ProcedureName { get; } = procedureName;

    /// <summary>
    /// A page of 1,000 clinical rows can outlast the 30-second SQL default.
    /// Matches the 120-second bulk flush and stays inside the 3-minute HTTP client timeout.
    /// </summary>
    public const int CommandTimeoutSeconds = 120;

    public Task<IReadOnlyList<JsonElement>> ReadPageAsync(
        string? afterKey,
        int limit,
        CancellationToken cancellationToken)
    {
        if (limit <= 0)
        {
            return Task.FromResult<IReadOnlyList<JsonElement>>([]);
        }

        return database.ExecuteAsync(
            (connection, token) => ReadPageAsync(connection, ProcedureName, afterKey, limit, token),
            cancellationToken);
    }

    internal static async Task<IReadOnlyList<JsonElement>> ReadPageAsync(
        SqlConnection connection,
        string procedureName,
        string? afterKey,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(procedureName, connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = CommandTimeoutSeconds,
        };
        command.Parameters.Add("@AfterKey", SqlDbType.NVarChar, 150).Value =
            string.IsNullOrWhiteSpace(afterKey) ? DBNull.Value : afterKey;
        command.Parameters.Add("@Limit", SqlDbType.Int).Value = limit;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<JsonElement>();

        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(ReadRecord(reader));
        }

        return rows;
    }

    internal static JsonElement ReadRecord(IDataRecord record)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        for (var ordinal = 0; ordinal < record.FieldCount; ordinal++)
        {
            if (record.IsDBNull(ordinal))
            {
                continue;
            }

            payload[record.GetName(ordinal)] = NormalizeValue(record.GetValue(ordinal));
        }

        return JsonSerializer.SerializeToElement(payload, PayloadJsonOptions);
    }

    private static object? NormalizeValue(object value) =>
        value switch
        {
            DateTime dateTime when dateTime.TimeOfDay == TimeSpan.Zero && dateTime == dateTime.Date
                => DateOnly.FromDateTime(dateTime),
            DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified), TimeSpan.Zero),
            DateTimeOffset dto => dto,
            byte[] bytes => Convert.ToBase64String(bytes),
            TimeSpan time => TimeOnly.FromTimeSpan(time).ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            _ => value,
        };
}
