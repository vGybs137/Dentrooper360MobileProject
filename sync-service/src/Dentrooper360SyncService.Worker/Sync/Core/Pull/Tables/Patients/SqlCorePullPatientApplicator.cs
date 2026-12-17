using System.Data;
using System.Data.Common;
using System.Globalization;
using Dentrooper360SyncService.Worker.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;

public sealed class SqlCorePullPatientApplicator(ICoreDatabase database) : ICorePullPatientApplicator
{
    public Task<CorePullPatientApplyResult> ApplyAsync(
        Guid customerId,
        CorePullPatientRow row,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);

        return database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, customerId, row, token),
            cancellationToken);
    }

    internal static async Task<CorePullPatientApplyResult> ApplyAsync(
        SqlConnection connection,
        Guid customerId,
        CorePullPatientRow row,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplyPatientSync", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        AddParameters(command, customerId, row);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = await ReadResultsAsync(reader, cancellationToken);

        return results.Count == 0
            ? new CorePullPatientApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "APPLY_FAILED",
                "Patient apply returned no result.")
            : results[0];
    }

    internal static void AddParameters(SqlCommand command, Guid customerId, CorePullPatientRow row)
    {
        command.Parameters.Add("@CustomerId", SqlDbType.UniqueIdentifier).Value = customerId;
        command.Parameters.Add("@MobileId", SqlDbType.NVarChar, 64).Value = row.MobileId;
        command.Parameters.Add("@Operation", SqlDbType.TinyInt).Value = row.Operation;
        command.Parameters.Add("@PersonMobileId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.PersonId);
        command.Parameters.Add("@CoreId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.CoreId);
        command.Parameters.Add("@CreatedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@UpdatedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@DeletedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@CurrencyId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.CurrencyId);
        command.Parameters.Add("@IsVip", SqlDbType.Bit).Value =
            row.IsVip.HasValue ? row.IsVip.Value : DBNull.Value;
        command.Parameters.Add("@FileDate", SqlDbType.DateTimeOffset).Value =
            row.FileDate.HasValue ? row.FileDate.Value : DBNull.Value;
        command.Parameters.Add("@ReferralSource", SqlDbType.NVarChar, -1).Value = ValueOrNull(row.ReferralSource);
        command.Parameters.Add("@Balance", SqlDbType.Int).Value =
            row.Balance.HasValue ? row.Balance.Value : DBNull.Value;
    }

    internal static async Task<IReadOnlyList<CorePullPatientApplyResult>> ReadResultsAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var mobileId = reader.GetOrdinal("MobileId");
        var coreId = reader.GetOrdinal("CoreId");
        var operation = reader.GetOrdinal("Operation");
        var succeeded = reader.GetOrdinal("Succeeded");
        var errorCode = reader.GetOrdinal("ErrorCode");
        var errorMessage = reader.GetOrdinal("ErrorMessage");
        var results = new List<CorePullPatientApplyResult>();

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new CorePullPatientApplyResult(
                reader.IsDBNull(mobileId) ? "" : reader.GetString(mobileId),
                ReadString(reader, coreId),
                Convert.ToByte(reader.GetValue(operation), CultureInfo.InvariantCulture),
                ReadSucceeded(reader.GetValue(succeeded)),
                ReadString(reader, errorCode),
                ReadString(reader, errorMessage)));
        }

        return results;
    }

    private static object ValueOrNull(string? value) =>
        value is null ? DBNull.Value : value;

    private static string? ReadString(DbDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static bool ReadSucceeded(object value) => value switch
    {
        bool bit => bit,
        byte number => number != 0,
        short number => number != 0,
        int number => number != 0,
        long number => number != 0,
        _ => Convert.ToBoolean(value, CultureInfo.InvariantCulture),
    };
}
