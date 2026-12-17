using System.Data;
using System.Globalization;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Abstraction;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;

public sealed class SqlCorePushTableHandler(
    ICoreDatabase database,
    string tableName,
    string claimProcedureName) : ICorePushTableHandler
{
    private static readonly JsonSerializerOptions PayloadJsonOptions = new()
    {
        PropertyNamingPolicy = null,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public string TableName { get; } = tableName;

    public string ClaimProcedureName { get; } = claimProcedureName;

    public Task<IReadOnlyList<CorePushClaimedChange>> ClaimAsync(
        Guid batchId,
        int limit,
        CancellationToken cancellationToken)
    {
        if (batchId == Guid.Empty)
        {
            throw new ArgumentException("Batch id is required.", nameof(batchId));
        }

        if (limit <= 0)
        {
            return Task.FromResult<IReadOnlyList<CorePushClaimedChange>>([]);
        }

        return database.ExecuteAsync(
            (connection, token) => ClaimAsync(connection, ClaimProcedureName, batchId, limit, token),
            cancellationToken);
    }

    internal static async Task<IReadOnlyList<CorePushClaimedChange>> ClaimAsync(
        SqlConnection connection,
        string procedureName,
        Guid batchId,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(procedureName, connection)
        {
            CommandType = CommandType.StoredProcedure,
        };
        command.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
        command.Parameters.Add("@Limit", SqlDbType.Int).Value = limit;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<CorePushClaimedChange>();

        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(ReadChange(reader));
        }

        return rows;
    }

    internal static CorePushClaimedChange ReadChange(IDataRecord record)
    {
        byte operation = 0;
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        for (var ordinal = 0; ordinal < record.FieldCount; ordinal++)
        {
            var name = record.GetName(ordinal);
            if (name.Equals("OutboxId", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (name.Equals("Operation", StringComparison.OrdinalIgnoreCase))
            {
                operation = Convert.ToByte(record.GetValue(ordinal), CultureInfo.InvariantCulture);
                continue;
            }

            if (record.IsDBNull(ordinal))
            {
                continue;
            }

            payload[name] = NormalizeValue(record.GetValue(ordinal));
        }

        return new CorePushClaimedChange(
            operation,
            JsonSerializer.SerializeToElement(payload, PayloadJsonOptions));
    }

    private static object? NormalizeValue(object value) =>
        value switch
        {
            DateTime dateTime when dateTime.TimeOfDay == TimeSpan.Zero && dateTime == dateTime.Date
                => DateOnly.FromDateTime(dateTime),
            DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified), TimeSpan.Zero),
            DateTimeOffset dto => dto,
            byte[] => Convert.ToBase64String((byte[])value),
            _ => value,
        };
}
