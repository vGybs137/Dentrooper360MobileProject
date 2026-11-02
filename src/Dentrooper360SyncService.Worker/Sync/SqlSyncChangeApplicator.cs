using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Sync;

public sealed class SqlSyncChangeApplicator(
    CoreDatabase database,
    ClinicSettings clinicSettings,
    ILogger<SqlSyncChangeApplicator> logger) : ISyncChangeApplicator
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
            (connection, token) => ApplyAsync(
                connection,
                customerId,
                table,
                operation,
                payload,
                mobileId,
                coreId,
                clinicSettings,
                logger,
                token),
            cancellationToken);

    public Task<IReadOnlyList<PersonSyncApplyResult>> ApplyPersonsAsync(
        Guid customerId,
        IReadOnlyList<PersonSyncRow> rows,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return Task.FromResult<IReadOnlyList<PersonSyncApplyResult>>([]);
        }

        return database.ExecuteAsync(
            (connection, token) => ApplyPersonsAsync(connection, customerId, rows, token),
            cancellationToken);
    }

    internal static async Task<IReadOnlyList<PersonSyncApplyResult>> ApplyPersonsAsync(
        SqlConnection connection,
        Guid customerId,
        IReadOnlyList<PersonSyncRow> rows,
        CancellationToken cancellationToken)
    {
        var results = new List<PersonSyncApplyResult>(rows.Count);
        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                results.Add(await ApplyPersonAsync(connection, customerId, row, cancellationToken));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                results.Add(new PersonSyncApplyResult(
                    row.MobileId,
                    row.CoreId,
                    row.Operation,
                    false,
                    "APPLY_FAILED",
                    exception.Message));
            }
        }

        return results;
    }

    internal static async Task<PersonSyncApplyResult> ApplyPersonAsync(
        SqlConnection connection,
        Guid customerId,
        PersonSyncRow row,
        CancellationToken cancellationToken)
    {
        await using var command = CreatePersonCommand(connection, customerId, row);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = await ReadResultsAsync(reader, cancellationToken);
        return results.Count == 1
            ? results[0]
            : new PersonSyncApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "APPLY_FAILED",
                "SP_ApplyPersonSync_V3 did not return exactly one result row.");
    }

    internal static SqlCommand CreatePersonCommand(SqlConnection connection, Guid customerId, PersonSyncRow row)
    {
        var command = new SqlCommand("SP_ApplyPersonSync_V3", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 60,
        };
        command.Parameters.Add(Parameter("@CustomerId", SqlDbType.UniqueIdentifier, customerId));
        command.Parameters.Add(Text("@MobileId", row.MobileId, 64));
        command.Parameters.Add(Parameter("@Operation", SqlDbType.TinyInt, row.Operation));
        command.Parameters.Add(Text("@CoreId", row.CoreId, 64));
        command.Parameters.Add(Text("@GenderId", row.GenderId, 64));
        command.Parameters.Add(Text("@BloodTypeId", row.BloodTypeId, 64));
        command.Parameters.Add(Text("@TitleId", row.TitleId, 64));
        command.Parameters.Add(Text("@FirstName", row.FirstName, 75));
        command.Parameters.Add(Text("@FatherName", row.FatherName, 75));
        command.Parameters.Add(Text("@LastName", row.LastName, 75));
        command.Parameters.Add(Parameter(
            "@BirthDate",
            SqlDbType.Date,
            row.BirthDate.HasValue ? row.BirthDate.Value.Date : (object)DBNull.Value));
        command.Parameters.Add(Text("@Address", row.Address, 250));
        command.Parameters.Add(Text("@CountryCode", row.CountryCode, 50));
        command.Parameters.Add(Text("@PhoneNumber", row.PhoneNumber, 50));
        command.Parameters.Add(Text("@EmailAddress", row.EmailAddress, 150));
        command.Parameters.Add(Parameter("@IsActive", SqlDbType.Bit, row.IsActive.HasValue ? row.IsActive.Value : (object)DBNull.Value));
        command.Parameters.Add(Text("@ProfilePhoto", row.ProfilePhoto, -1));
        command.Parameters.Add(Parameter("@UseIraqFullName", SqlDbType.Bit, false));
        return command;
    }

    internal static async Task<ApplySyncChangeResult> ApplyAsync(
        SqlConnection connection,
        Guid customerId,
        string table,
        string operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        ClinicSettings clinicSettings,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (string.Equals(table, "patients", StringComparison.OrdinalIgnoreCase))
        {
            return await ApplyPatientAsync(connection, customerId, operation, payload, mobileId, coreId, cancellationToken);
        }

        if (string.Equals(table, "appointments", StringComparison.OrdinalIgnoreCase))
        {
            return await ApplyAppointmentAsync(
                connection,
                customerId,
                operation,
                payload,
                mobileId,
                coreId,
                clinicSettings,
                logger,
                cancellationToken);
        }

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

    internal static async Task<ApplySyncChangeResult> ApplyPatientAsync(
        SqlConnection connection,
        Guid customerId,
        string operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        CancellationToken cancellationToken)
    {
        if (MapOperation(operation) is not byte operationCode)
        {
            return new ApplySyncChangeResult(false, coreId, "INVALID_OPERATION", "Patient operation is not created, updated, or deleted.");
        }

        var personMobileId = ReadString(payload, "person_id", "PersonMobileId");
        if (string.IsNullOrWhiteSpace(personMobileId))
        {
            return new ApplySyncChangeResult(false, coreId, "INVALID_INPUT", "Patient row is missing person_id.");
        }

        await using var command = CreatePatientCommand(connection, customerId, operationCode, payload, mobileId, coreId, personMobileId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = await ReadResultsAsync(reader, cancellationToken);
        if (results.Count != 1)
        {
            return new ApplySyncChangeResult(false, coreId, "APPLY_FAILED", "SP_ApplyPatientSync_V3 did not return exactly one result row.");
        }

        var result = results[0];
        return new ApplySyncChangeResult(result.Succeeded, result.CoreId, result.ErrorCode, result.ErrorMessage);
    }

    internal static async Task<ApplySyncChangeResult> ApplyAppointmentAsync(
        SqlConnection connection,
        Guid customerId,
        string operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        ClinicSettings clinicSettings,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (MapOperation(operation) is not byte operationCode)
        {
            return new ApplySyncChangeResult(false, coreId, "INVALID_OPERATION", "Appointment operation is not created, updated, or deleted.");
        }

        if (clinicSettings.ClinicTimeZone is not TimeZoneInfo clinicTimeZone)
        {
            var message = string.IsNullOrWhiteSpace(clinicSettings.TimeZoneId)
                ? "Clinic:TimeZoneId is required before appointment times can be stored."
                : $"Clinic:TimeZoneId '{clinicSettings.TimeZoneId}' is not a valid time zone.";
            logger.LogError("Appointment {MobileId} was not written. {Message}", mobileId, message);
            return new ApplySyncChangeResult(false, coreId, "CLINIC_TIMEZONE_REQUIRED", message);
        }

        await using var command = CreateAppointmentCommand(
            connection,
            customerId,
            operationCode,
            payload,
            mobileId,
            coreId,
            clinicTimeZone);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = await ReadResultsAsync(reader, cancellationToken);
        if (results.Count != 1)
        {
            return new ApplySyncChangeResult(false, coreId, "APPLY_FAILED", "SP_ApplyAppointmentSync_V3 did not return exactly one result row.");
        }

        var result = results[0];
        return new ApplySyncChangeResult(result.Succeeded, result.CoreId, result.ErrorCode, result.ErrorMessage);
    }

    internal static SqlCommand CreateAppointmentCommand(
        SqlConnection connection,
        Guid customerId,
        byte operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        TimeZoneInfo clinicTimeZone)
    {
        var command = new SqlCommand("SP_ApplyAppointmentSync_V3", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 60,
        };
        command.Parameters.Add(Parameter("@CustomerId", SqlDbType.UniqueIdentifier, customerId));
        command.Parameters.Add(Text("@MobileId", mobileId, 64));
        command.Parameters.Add(Parameter("@Operation", SqlDbType.TinyInt, operation));
        command.Parameters.Add(Text("@PatientMobileId", ReadString(payload, "patient_id", "PatientMobileId"), 64));
        command.Parameters.Add(Text("@CoreId", coreId, 64));
        command.Parameters.Add(Text("@ProviderId", ReadString(payload, "provider_id", "ProviderId"), 64));
        command.Parameters.Add(Text("@TypeId", ReadString(payload, "type_id", "TypeId"), 64));
        command.Parameters.Add(Text("@LocationId", ReadString(payload, "location_id", "LocationId"), 64));
        command.Parameters.Add(PreservedText("@Subject", ReadString(payload, "subject", "Subject"), -1));
        command.Parameters.Add(PreservedText("@Status", ReadString(payload, "status", "Status"), 100));
        command.Parameters.Add(PreservedText("@Description", ReadString(payload, "description", "Description"), -1));
        command.Parameters.Add(Offset("@StartTime", ToClinicWallClock(ReadDateTimeOffset(payload, "start_time", "StartTime"), clinicTimeZone)));
        command.Parameters.Add(Offset("@EndTime", ToClinicWallClock(ReadDateTimeOffset(payload, "end_time", "EndTime"), clinicTimeZone)));
        command.Parameters.Add(Offset("@CreatedAt", ToClinicWallClock(ReadDateTimeOffset(payload, "created_at", "CreatedAt"), clinicTimeZone)));
        command.Parameters.Add(Offset("@UpdatedAt", ToClinicWallClock(ReadDateTimeOffset(payload, "updated_at", "UpdatedAt"), clinicTimeZone)));
        command.Parameters.Add(Offset("@DeletedAt", ToClinicWallClock(ReadDateTimeOffset(payload, "deleted_at", "DeletedAt"), clinicTimeZone)));
        return command;
    }

    internal static DateTimeOffset? ToClinicWallClock(DateTimeOffset? value, TimeZoneInfo clinicTimeZone) =>
        value.HasValue ? TimeZoneInfo.ConvertTime(value.Value, clinicTimeZone) : null;

    internal static SqlCommand CreatePatientCommand(
        SqlConnection connection,
        Guid customerId,
        byte operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        string personMobileId)
    {
        var command = new SqlCommand("SP_ApplyPatientSync_V3", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 60,
        };
        command.Parameters.Add(Parameter("@CustomerId", SqlDbType.UniqueIdentifier, customerId));
        command.Parameters.Add(Text("@MobileId", mobileId, 64));
        command.Parameters.Add(Parameter("@Operation", SqlDbType.TinyInt, operation));
        command.Parameters.Add(Text("@PersonMobileId", personMobileId, 64));
        command.Parameters.Add(Text("@CoreId", coreId, 64));
        command.Parameters.Add(Offset("@CreatedAt", ReadDateTimeOffset(payload, "created_at", "CreatedAt")));
        command.Parameters.Add(Offset("@UpdatedAt", ReadDateTimeOffset(payload, "updated_at", "UpdatedAt")));
        command.Parameters.Add(Offset("@DeletedAt", ReadDateTimeOffset(payload, "deleted_at", "DeletedAt")));
        command.Parameters.Add(Text("@CurrencyId", ReadString(payload, "currency_id", "CurrencyId"), 64));
        command.Parameters.Add(Parameter("@IsVip", SqlDbType.Bit, ReadBool(payload, "is_vip", "IsVip") is bool vip ? vip : (object)DBNull.Value));
        command.Parameters.Add(Offset("@FileDate", ReadDateTimeOffset(payload, "file_date", "FileDate")));
        command.Parameters.Add(Text("@ReferralSource", ReadString(payload, "referral_source", "ReferralSource"), -1));
        command.Parameters.Add(Parameter("@Balance", SqlDbType.Int, ReadInt(payload, "balance", "Balance") is int balance ? balance : (object)DBNull.Value));
        return command;
    }

    internal static async Task<IReadOnlyList<PersonSyncApplyResult>> ReadResultsAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var mobileId = reader.GetOrdinal("MobileId");
        var coreId = reader.GetOrdinal("CoreId");
        var operation = reader.GetOrdinal("Operation");
        var succeeded = reader.GetOrdinal("Succeeded");
        var errorCode = reader.GetOrdinal("ErrorCode");
        var errorMessage = reader.GetOrdinal("ErrorMessage");
        var results = new List<PersonSyncApplyResult>();
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new PersonSyncApplyResult(
                reader.IsDBNull(mobileId) ? "" : reader.GetString(mobileId),
                ReadString(reader, coreId),
                Convert.ToByte(reader.GetValue(operation), CultureInfo.InvariantCulture),
                ReadSucceeded(reader.GetValue(succeeded)),
                ReadString(reader, errorCode),
                ReadString(reader, errorMessage)));
        }

        return results;
    }

    private static byte? MapOperation(string operation) => operation switch
    {
        "created" => PersonSyncBatch.Create,
        "updated" => PersonSyncBatch.Update,
        "deleted" => PersonSyncBatch.Delete,
        _ => null,
    };

    private static SqlParameter Parameter(string name, SqlDbType type, object value) =>
        new(name, type) { Value = value };

    private static SqlParameter Text(string name, string? value, int size) =>
        new(name, SqlDbType.NVarChar, size) { Value = string.IsNullOrWhiteSpace(value) ? DBNull.Value : value };

    private static SqlParameter PreservedText(string name, string? value, int size) =>
        new(name, SqlDbType.NVarChar, size) { Value = value is null ? DBNull.Value : value };

    private static SqlParameter Offset(string name, DateTimeOffset? value) =>
        new(name, SqlDbType.DateTimeOffset) { Value = value.HasValue ? value.Value : (object)DBNull.Value };

    private static string? NullIfDbNull(object? value) =>
        value is null or DBNull ? null : Convert.ToString(value);

    private static string? ReadString(DbDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static string? ReadString(JsonElement payload, string snakeName, string pascalName)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!payload.TryGetProperty(snakeName, out var value) && !payload.TryGetProperty(pascalName, out value))
        {
            return null;
        }

        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static bool? ReadBool(JsonElement payload, string snakeName, string pascalName)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!payload.TryGetProperty(snakeName, out var value) && !payload.TryGetProperty(pascalName, out value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number when value.TryGetInt32(out var number) => number != 0,
            _ => null,
        };
    }

    private static int? ReadInt(JsonElement payload, string snakeName, string pascalName)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!payload.TryGetProperty(snakeName, out var value) && !payload.TryGetProperty(pascalName, out value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var numeric))
        {
            return numeric;
        }

        return value.ValueKind == JsonValueKind.String
            && int.TryParse(value.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static DateTimeOffset? ReadDateTimeOffset(JsonElement payload, string snakeName, string pascalName)
    {
        var text = ReadString(payload, snakeName, pascalName);
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : null;
    }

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
