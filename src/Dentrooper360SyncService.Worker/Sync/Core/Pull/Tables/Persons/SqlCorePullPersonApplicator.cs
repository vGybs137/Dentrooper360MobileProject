using System.Data;
using System.Data.Common;
using System.Globalization;
using Dentrooper360SyncService.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Persons;

public sealed class SqlCorePullPersonApplicator(CoreDatabase database) : ICorePullPersonApplicator
{
    public Task<CorePullPersonApplyResult> ApplyAsync(CorePullPersonRow row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);

        return database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, row, token),
            cancellationToken);
    }

    internal static async Task<CorePullPersonApplyResult> ApplyAsync(
        SqlConnection connection,
        CorePullPersonRow row,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplyPersonSync", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        command.Parameters.Add(CreateRowsParameter(row));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = await ReadResultsAsync(reader, cancellationToken);

        return results.Count == 0
            ? new CorePullPersonApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "APPLY_FAILED",
                "Person apply returned no result.")
            : results[0];
    }

    internal static SqlParameter CreateRowsParameter(CorePullPersonRow row) =>
        new("@Rows", SqlDbType.Structured)
        {
            TypeName = "dbo.PersonSyncRow",
            Value = CreatePersonTable(row),
        };

    internal static DataTable CreatePersonTable(CorePullPersonRow row)
    {
        var table = new DataTable();

        table.Columns.Add("Operation", typeof(byte));
        table.Columns.Add("MobileId", typeof(string));
        table.Columns.Add("CoreId", typeof(string));
        table.Columns.Add("GenderId", typeof(string));
        table.Columns.Add("BloodTypeId", typeof(string));
        table.Columns.Add("TitleId", typeof(string));
        table.Columns.Add("FirstName", typeof(string));
        table.Columns.Add("FatherName", typeof(string));
        table.Columns.Add("LastName", typeof(string));
        table.Columns.Add("BirthDate", typeof(DateTime));
        table.Columns.Add("Address", typeof(string));
        table.Columns.Add("CountryCode", typeof(string));
        table.Columns.Add("PhoneNumber", typeof(string));
        table.Columns.Add("EmailAddress", typeof(string));
        table.Columns.Add("IsActive", typeof(bool));
        table.Columns.Add("ProfilePhoto", typeof(string));

        table.Rows.Add(
            row.Operation,
            row.MobileId,
            ValueOrNull(row.CoreId),
            ValueOrNull(row.GenderId),
            ValueOrNull(row.BloodTypeId),
            ValueOrNull(row.TitleId),
            ValueOrNull(row.FirstName),
            ValueOrNull(row.FatherName),
            ValueOrNull(row.LastName),
            row.BirthDate.HasValue ? row.BirthDate.Value : DBNull.Value,
            ValueOrNull(row.Address),
            ValueOrNull(row.CountryCode),
            ValueOrNull(row.PhoneNumber),
            ValueOrNull(row.EmailAddress),
            row.IsActive.HasValue ? row.IsActive.Value : DBNull.Value,
            ValueOrNull(row.ProfilePhoto));

        return table;
    }

    internal static async Task<IReadOnlyList<CorePullPersonApplyResult>> ReadResultsAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var mobileId = reader.GetOrdinal("MobileId");
        var coreId = reader.GetOrdinal("CoreId");
        var operation = reader.GetOrdinal("Operation");
        var succeeded = reader.GetOrdinal("Succeeded");
        var errorCode = reader.GetOrdinal("ErrorCode");
        var errorMessage = reader.GetOrdinal("ErrorMessage");
        var results = new List<CorePullPersonApplyResult>();

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new CorePullPersonApplyResult(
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
