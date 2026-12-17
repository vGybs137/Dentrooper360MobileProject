using System.Data;
using System.Data.Common;
using System.Globalization;
using Dentrooper360SyncService.Worker.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;

public sealed class SqlCorePullPersonApplicator(ICoreDatabase database) : ICorePullPersonApplicator
{
    public Task<CorePullPersonApplyResult> ApplyAsync(
        Guid customerId,
        CorePullPersonRow row,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);

        return database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, customerId, row, token),
            cancellationToken);
    }

    internal static async Task<CorePullPersonApplyResult> ApplyAsync(
        SqlConnection connection,
        Guid customerId,
        CorePullPersonRow row,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplyPersonSync", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        AddParameters(command, customerId, row);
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

    internal static void AddParameters(SqlCommand command, Guid customerId, CorePullPersonRow row)
    {
        command.Parameters.Add("@CustomerId", SqlDbType.UniqueIdentifier).Value = customerId;
        command.Parameters.Add("@MobileId", SqlDbType.NVarChar, 64).Value = row.MobileId;
        command.Parameters.Add("@Operation", SqlDbType.TinyInt).Value = row.Operation;
        command.Parameters.Add("@CoreId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.CoreId);
        command.Parameters.Add("@CreatedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@UpdatedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@DeletedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@GenderId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.GenderId);
        command.Parameters.Add("@BloodTypeId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.BloodTypeId);
        command.Parameters.Add("@TitleId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.TitleId);
        command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 75).Value = ValueOrNull(row.FirstName);
        command.Parameters.Add("@FatherName", SqlDbType.NVarChar, 75).Value = ValueOrNull(row.FatherName);
        command.Parameters.Add("@LastName", SqlDbType.NVarChar, 75).Value = ValueOrNull(row.LastName);
        command.Parameters.Add("@BirthDate", SqlDbType.Date).Value =
            row.BirthDate.HasValue ? row.BirthDate.Value.Date : DBNull.Value;
        command.Parameters.Add("@Address", SqlDbType.NVarChar, 250).Value = ValueOrNull(row.Address);
        command.Parameters.Add("@CountryCode", SqlDbType.NVarChar, 50).Value = ValueOrNull(row.CountryCode);
        command.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 50).Value = ValueOrNull(row.PhoneNumber);
        command.Parameters.Add("@EmailAddress", SqlDbType.NVarChar, 150).Value = ValueOrNull(row.EmailAddress);
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value =
            row.IsActive.HasValue ? row.IsActive.Value : DBNull.Value;
        command.Parameters.Add("@ProfilePhoto", SqlDbType.NVarChar, -1).Value = ValueOrNull(row.ProfilePhoto);
        // License-driven Iraq full-name flag is not yet exposed to pull apply; SP default is 0.
        command.Parameters.Add("@UseIraqFullName", SqlDbType.Bit).Value = false;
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
