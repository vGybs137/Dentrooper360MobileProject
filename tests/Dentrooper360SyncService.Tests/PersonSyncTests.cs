using System.Data;
using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Sync;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public class PersonSyncTests
{
    [Fact]
    public void Person_command_calls_v3_with_scalar_parameters()
    {
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var birth = new DateTime(1990, 4, 2);
        var row = new PersonSyncRow(0, "m1", null, "g", null, null, "Ada", "Pat", "Lovelace", birth, "Street", "US", "555", "ada@example.com", null, null);
        using var connection = new SqlConnection();
        using var command = SqlSyncChangeApplicator.CreatePersonCommand(connection, customerId, row);

        Assert.Equal("SP_ApplyPersonSync_V3", command.CommandText);
        Assert.Equal(CommandType.StoredProcedure, command.CommandType);
        Assert.Equal(customerId, command.Parameters["@CustomerId"].Value);
        Assert.Equal("m1", command.Parameters["@MobileId"].Value);
        Assert.Equal((byte)0, command.Parameters["@Operation"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@CoreId"].Value);
        Assert.Equal("Ada", command.Parameters["@FirstName"].Value);
        Assert.Equal(birth.Date, command.Parameters["@BirthDate"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@IsActive"].Value);
        Assert.Equal(false, command.Parameters["@UseIraqFullName"].Value);
    }

    [Fact]
    public void Patient_command_calls_v3_with_person_mobile_id()
    {
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        using var payload = JsonDocument.Parse(
            """{"mobile_id":"patient-1","person_id":"person-1","currency_id":"4","is_vip":false,"balance":0}""");
        using var connection = new SqlConnection();
        using var command = SqlSyncChangeApplicator.CreatePatientCommand(
            connection,
            customerId,
            PersonSyncBatch.Create,
            payload.RootElement,
            "patient-1",
            null,
            "person-1");

        Assert.Equal("SP_ApplyPatientSync_V3", command.CommandText);
        Assert.Equal(customerId, command.Parameters["@CustomerId"].Value);
        Assert.Equal("patient-1", command.Parameters["@MobileId"].Value);
        Assert.Equal("person-1", command.Parameters["@PersonMobileId"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@CoreId"].Value);
        Assert.Equal("4", command.Parameters["@CurrencyId"].Value);
        Assert.Equal(false, command.Parameters["@IsVip"].Value);
        Assert.Equal(0, command.Parameters["@Balance"].Value);
    }

    [Fact]
    public async Task Result_reader_returns_identity_core_id_and_not_found()
    {
        using var table = new DataTable();
        table.Columns.Add("MobileId", typeof(string));
        table.Columns.Add("CoreId", typeof(string));
        table.Columns.Add("Operation", typeof(byte));
        table.Columns.Add("Succeeded", typeof(bool));
        table.Columns.Add("ErrorCode", typeof(string));
        table.Columns.Add("ErrorMessage", typeof(string));
        table.Rows.Add("m1", "42", (byte)0, true, DBNull.Value, DBNull.Value);
        table.Rows.Add("m2", "7", (byte)1, false, "NOT_FOUND", "Person was not found.");
        using var reader = table.CreateDataReader();

        var results = await SqlSyncChangeApplicator.ReadResultsAsync(reader, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal("m1", results[0].MobileId);
        Assert.Equal("42", results[0].CoreId);
        Assert.Equal(PersonSyncBatch.Create, results[0].Operation);
        Assert.True(results[0].Succeeded);
        Assert.Null(results[0].ErrorCode);
        Assert.Equal("m2", results[1].MobileId);
        Assert.False(results[1].Succeeded);
        Assert.Equal("NOT_FOUND", results[1].ErrorCode);
        Assert.Equal("Person was not found.", results[1].ErrorMessage);
    }

    [Fact]
    public void Appointment_create_command_maps_pull_fields_and_clinic_wall_clock()
    {
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var clinic = TimeZoneInfo.CreateCustomTimeZone("ClinicTest", TimeSpan.FromHours(2), "Clinic test", "Clinic test");
        var mobileId = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        using var payload = JsonDocument.Parse(
            """
            {
              "mobile_id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
              "patient_id": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "provider_id": "15",
              "type_id": "3",
              "location_id": "7",
              "subject": "",
              "status": "New",
              "description": "note",
              "start_time": "2026-11-02T12:00:00+00:00",
              "end_time": "2026-11-02T12:30:00+00:00",
              "created_at": "2026-11-02T10:00:00+00:00",
              "updated_at": "2026-11-02T11:00:00+00:00"
            }
            """);
        using var connection = new SqlConnection();
        using var command = SqlSyncChangeApplicator.CreateAppointmentCommand(
            connection,
            customerId,
            PersonSyncBatch.Create,
            payload.RootElement,
            mobileId,
            null,
            clinic);

        Assert.Equal("SP_ApplyAppointmentSync_V3", command.CommandText);
        Assert.Equal(CommandType.StoredProcedure, command.CommandType);
        Assert.Equal(60, command.CommandTimeout);
        Assert.Equal(customerId, command.Parameters["@CustomerId"].Value);
        Assert.Equal(mobileId, command.Parameters["@MobileId"].Value);
        Assert.Equal((byte)0, command.Parameters["@Operation"].Value);
        Assert.Equal("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb", command.Parameters["@PatientMobileId"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@CoreId"].Value);
        Assert.Equal("15", command.Parameters["@ProviderId"].Value);
        Assert.Equal("3", command.Parameters["@TypeId"].Value);
        Assert.Equal("7", command.Parameters["@LocationId"].Value);
        Assert.Equal("", command.Parameters["@Subject"].Value);
        Assert.Equal("New", command.Parameters["@Status"].Value);
        Assert.Equal("note", command.Parameters["@Description"].Value);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 14, 0, 0, TimeSpan.FromHours(2)), command.Parameters["@StartTime"].Value);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 14, 30, 0, TimeSpan.FromHours(2)), command.Parameters["@EndTime"].Value);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.FromHours(2)), command.Parameters["@CreatedAt"].Value);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 13, 0, 0, TimeSpan.FromHours(2)), command.Parameters["@UpdatedAt"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@DeletedAt"].Value);
    }

    [Fact]
    public void Appointment_update_and_delete_commands_keep_the_operation_and_optional_fields()
    {
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var clinic = TimeZoneInfo.CreateCustomTimeZone("ClinicTest", TimeSpan.FromHours(2), "Clinic test", "Clinic test");
        using var updatePayload = JsonDocument.Parse("""{"patient_id":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb","start_time":"2026-11-02T08:00:00+00:00"}""");
        using var deletePayload = JsonDocument.Parse("""{"patient_id":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb","deleted_at":"2026-11-02T09:00:00+00:00"}""");
        using var connection = new SqlConnection();
        using var update = SqlSyncChangeApplicator.CreateAppointmentCommand(
            connection, customerId, PersonSyncBatch.Update, updatePayload.RootElement, "appt-1", "44", clinic);
        using var delete = SqlSyncChangeApplicator.CreateAppointmentCommand(
            connection, customerId, PersonSyncBatch.Delete, deletePayload.RootElement, "appt-1", "44", clinic);

        Assert.Equal((byte)1, update.Parameters["@Operation"].Value);
        Assert.Equal("44", update.Parameters["@CoreId"].Value);
        Assert.Equal(DBNull.Value, update.Parameters["@LocationId"].Value);
        Assert.Equal(DBNull.Value, update.Parameters["@ProviderId"].Value);
        Assert.Equal(DBNull.Value, update.Parameters["@Subject"].Value);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.FromHours(2)), update.Parameters["@StartTime"].Value);
        Assert.Equal(DBNull.Value, update.Parameters["@EndTime"].Value);
        Assert.Equal((byte)2, delete.Parameters["@Operation"].Value);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 11, 0, 0, TimeSpan.FromHours(2)), delete.Parameters["@DeletedAt"].Value);
    }

    [Fact]
    public async Task Missing_clinic_timezone_rejects_the_appointment_before_sql()
    {
        using var directory = new TempConfigDirectory();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Clinic:TimeZoneId"] = "Not/AZone" })
            .Build();
        using var payload = JsonDocument.Parse("""{"patient_id":"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"}""");
        using var connection = new SqlConnection();

        var result = await SqlSyncChangeApplicator.ApplyAppointmentAsync(
            connection,
            Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73"),
            "created",
            payload.RootElement,
            "appt-1",
            null,
            new ClinicSettings(configuration, directory.Path),
            NullLogger<SqlSyncChangeApplicator>.Instance,
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("CLINIC_TIMEZONE_REQUIRED", result.ErrorCode);
        Assert.Contains("Not/AZone", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Prepare_removes_duplicate_rows_and_blank_core_ids()
    {
        var changes = new SyncTableChanges
        {
            Created = [Person("m1"), Person("m1")],
            Updated = [Person("m2", " "), Person("m3", "9"), Person("m4", "9")],
        };

        var preparation = PersonSyncBatch.Prepare(changes);

        Assert.Equal(["m1", "m2", "m3"], preparation.Rows.Select(row => row.MobileId).ToArray());
        Assert.Null(preparation.Rows[1].CoreId);
        Assert.Equal("9", preparation.Rows[2].CoreId);
        Assert.Equal(2, preparation.Rejections.Count);
        Assert.All(preparation.Rejections, rejection => Assert.Equal("DUPLICATE_ROW", rejection.Code));
        Assert.Equal("m1", preparation.Rejections[0].MobileId);
        Assert.Equal("m4", preparation.Rejections[1].MobileId);
    }

    private static JsonElement Person(string mobileId, string? coreId = null)
    {
        var core = coreId is null ? "" : $""" ,"core_id":"{coreId}" """;
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"{{core}}}""");
        return document.RootElement.Clone();
    }
}
