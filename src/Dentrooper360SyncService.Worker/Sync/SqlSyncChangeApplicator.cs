using System.Data;
using System.Text.Json;
using Dentrooper360SyncService.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Sync;

public sealed class SqlSyncChangeApplicator(CoreDatabase database) : ISyncChangeApplicator
{
    public Task<ApplySyncChangeResult> ApplyAsync(
        Guid customerId,
        string table,
        string operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, customerId, table, operation, payload, mobileId, coreId, token),
            cancellationToken);

    internal static async Task<ApplySyncChangeResult> ApplyAsync(
        SqlConnection connection,
        Guid customerId,
        string table,
        string operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplySyncChange", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };
        command.Parameters.AddWithValue("@CustomerId", customerId.ToString());
        command.Parameters.AddWithValue("@Table", table);
        command.Parameters.AddWithValue("@Operation", operation);
        command.Parameters.AddWithValue("@Payload", payload.GetRawText());
        command.Parameters.AddWithValue("@MobileId", (object?)mobileId ?? DBNull.Value);

        var coreIdParameter = new SqlParameter("@CoreId", SqlDbType.NVarChar, 64)
        {
            Direction = ParameterDirection.InputOutput,
            Value = string.IsNullOrWhiteSpace(coreId) ? DBNull.Value : coreId,
        };
        var succeededParameter = new SqlParameter("@Succeeded", SqlDbType.Bit)
        {
            Direction = ParameterDirection.Output,
        };
        var errorCodeParameter = new SqlParameter("@ErrorCode", SqlDbType.NVarChar, 64)
        {
            Direction = ParameterDirection.Output,
        };
        var errorMessageParameter = new SqlParameter("@ErrorMessage", SqlDbType.NVarChar, 4000)
        {
            Direction = ParameterDirection.Output,
        };
        command.Parameters.Add(coreIdParameter);
        command.Parameters.Add(succeededParameter);
        command.Parameters.Add(errorCodeParameter);
        command.Parameters.Add(errorMessageParameter);

        await command.ExecuteNonQueryAsync(cancellationToken);

        var succeeded = succeededParameter.Value is true or (byte)1 or 1;

        return new ApplySyncChangeResult(
            succeeded,
            NullIfDbNull(coreIdParameter.Value),
            NullIfDbNull(errorCodeParameter.Value),
            NullIfDbNull(errorMessageParameter.Value));
    }

    private static string? NullIfDbNull(object? value) =>
        value is null or DBNull ? null : Convert.ToString(value);
}
