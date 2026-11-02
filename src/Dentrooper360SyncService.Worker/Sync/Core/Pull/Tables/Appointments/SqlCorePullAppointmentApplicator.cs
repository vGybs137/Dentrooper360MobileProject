using System.Data;
using System.Data.Common;
using System.Globalization;
using Dentrooper360SyncService.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Appointments;

public sealed class SqlCorePullAppointmentApplicator(CoreDatabase database) : ICorePullAppointmentApplicator
{
    public Task<CorePullAppointmentApplyResult> ApplyAsync(CorePullAppointmentRow row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        return database.ExecuteAsync(
            (connection, token) => ApplyAsync(connection, row, token),
            cancellationToken);
    }

    internal static async Task<CorePullAppointmentApplyResult> ApplyAsync(
        SqlConnection connection,
        CorePullAppointmentRow row,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_ApplyAppointmentSync", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        command.Parameters.Add(CreateRowsParameter(row));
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

    internal static SqlParameter CreateRowsParameter(CorePullAppointmentRow row) =>
        new("@Rows", SqlDbType.Structured)
        {
            TypeName = "dbo.AppointmentSyncRow",
            Value = CreateAppointmentTable(row),
        };

    internal static DataTable CreateAppointmentTable(CorePullAppointmentRow row)
    {
        var table = new DataTable();
        table.Columns.Add("Operation", typeof(byte));
        table.Columns.Add("MobileId", typeof(string));
        table.Columns.Add("CoreId", typeof(string));
        table.Columns.Add("ProviderId", typeof(string));
        table.Columns.Add("PatientId", typeof(string));
        table.Columns.Add("TypeId", typeof(string));
        table.Columns.Add("LocationId", typeof(string));
        table.Columns.Add("Subject", typeof(string));
        table.Columns.Add("Status", typeof(string));
        table.Columns.Add("Description", typeof(string));
        table.Columns.Add("StartTime", typeof(DateTime));
        table.Columns.Add("EndTime", typeof(DateTime));
        table.Rows.Add(
            row.Operation,
            row.MobileId,
            ValueOrNull(row.CoreId),
            ValueOrNull(row.ProviderId),
            ValueOrNull(row.PatientId),
            ValueOrNull(row.TypeId),
            ValueOrNull(row.LocationId),
            ValueOrNull(row.Subject),
            ValueOrNull(row.Status),
            ValueOrNull(row.Description),
            row.StartTime.HasValue ? row.StartTime.Value : DBNull.Value,
            row.EndTime.HasValue ? row.EndTime.Value : DBNull.Value);
        return table;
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
