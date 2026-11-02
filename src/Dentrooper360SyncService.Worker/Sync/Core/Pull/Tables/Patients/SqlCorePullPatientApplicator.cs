using System.Data;
using System.Data.Common;
using System.Globalization;
using Dentrooper360SyncService.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Patients;

public sealed class SqlCorePullPatientApplicator(CoreDatabase database) : ICorePullPatientApplicator
{
    public Task<CorePullPatientApplyResult> ApplyAsync(CorePullPatientRow row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        return database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, row, token),
            cancellationToken);
    }

    internal static async Task<CorePullPatientApplyResult> ApplyAsync(
        SqlConnection connection,
        CorePullPatientRow row,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplyPatientSync", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        command.Parameters.Add(CreateRowsParameter(row));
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

    internal static SqlParameter CreateRowsParameter(CorePullPatientRow row) =>
        new("@Rows", SqlDbType.Structured)
        {
            TypeName = "dbo.PatientSyncRow",
            Value = CreatePatientTable(row),
        };

    internal static DataTable CreatePatientTable(CorePullPatientRow row)
    {
        var table = new DataTable();

        table.Columns.Add("Operation", typeof(byte));
        table.Columns.Add("MobileId", typeof(string));
        table.Columns.Add("CoreId", typeof(string));
        table.Columns.Add("PersonId", typeof(string));
        table.Columns.Add("CurrencyId", typeof(string));
        table.Columns.Add("IsVip", typeof(bool));
        table.Columns.Add("FileDate", typeof(DateTime));
        table.Columns.Add("ReferralSource", typeof(string));
        table.Columns.Add("Balance", typeof(int));
        table.Rows.Add(
            row.Operation,
            row.MobileId,
            ValueOrNull(row.CoreId),
            ValueOrNull(row.PersonId),
            ValueOrNull(row.CurrencyId),
            row.IsVip.HasValue ? row.IsVip.Value : DBNull.Value,
            row.FileDate.HasValue ? row.FileDate.Value : DBNull.Value,
            ValueOrNull(row.ReferralSource),
            row.Balance.HasValue ? row.Balance.Value : DBNull.Value);
        return table;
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
