using System.Data;
using System.Data.Common;
using System.Globalization;
using Dentrooper360SyncService.Worker.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;

public sealed class SqlCorePullAppointmentApplicator(ICoreDatabase database) : ICorePullAppointmentApplicator
{
    public Task<CorePullAppointmentApplyResult> ApplyAsync(
        Guid customerId,
        CorePullAppointmentRow row,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);

        return database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, customerId, row, token),
            cancellationToken);
    }

    internal static async Task<CorePullAppointmentApplyResult> ApplyAsync(
        SqlConnection connection,
        Guid customerId,
        CorePullAppointmentRow row,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplyAppointmentSync", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        AddParameters(command, customerId, row);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = await ReadResultsAsync(reader, cancellationToken);

        return results.Count == 0
            ? new CorePullAppointmentApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "APPLY_FAILED",
                "Appointment apply returned no result.")
            : results[0];
    }

    internal static void AddParameters(SqlCommand command, Guid customerId, CorePullAppointmentRow row)
    {
        command.Parameters.Add("@CustomerId", SqlDbType.UniqueIdentifier).Value = customerId;
        command.Parameters.Add("@MobileId", SqlDbType.NVarChar, 64).Value = row.MobileId;
        command.Parameters.Add("@Operation", SqlDbType.TinyInt).Value = row.Operation;
        command.Parameters.Add("@PatientMobileId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.PatientId);
        command.Parameters.Add("@CoreId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.CoreId);
        command.Parameters.Add("@ProviderId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.ProviderId);
        command.Parameters.Add("@TypeId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.TypeId);
        command.Parameters.Add("@LocationId", SqlDbType.NVarChar, 64).Value = ValueOrNull(row.LocationId);
        command.Parameters.Add("@Subject", SqlDbType.NVarChar, -1).Value = ValueOrNull(row.Subject);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 100).Value = ValueOrNull(row.Status);
        command.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value = ValueOrNull(row.Description);
        command.Parameters.Add("@StartTime", SqlDbType.DateTimeOffset).Value =
            row.StartTime.HasValue ? row.StartTime.Value : DBNull.Value;
        command.Parameters.Add("@EndTime", SqlDbType.DateTimeOffset).Value =
            row.EndTime.HasValue ? row.EndTime.Value : DBNull.Value;
        command.Parameters.Add("@CreatedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@UpdatedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
        command.Parameters.Add("@DeletedAt", SqlDbType.DateTimeOffset).Value = DBNull.Value;
    }

    internal static async Task<IReadOnlyList<CorePullAppointmentApplyResult>> ReadResultsAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var mobileId = reader.GetOrdinal("MobileId");
        var coreId = reader.GetOrdinal("CoreId");
        var operation = reader.GetOrdinal("Operation");
        var succeeded = reader.GetOrdinal("Succeeded");
        var errorCode = reader.GetOrdinal("ErrorCode");
        var errorMessage = reader.GetOrdinal("ErrorMessage");
        var results = new List<CorePullAppointmentApplyResult>();

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new CorePullAppointmentApplyResult(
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
