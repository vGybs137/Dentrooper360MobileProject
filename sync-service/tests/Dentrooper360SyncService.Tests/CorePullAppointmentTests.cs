using System.Data;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CorePullAppointmentTests
{
    [Fact]
    public void Scalar_parameters_match_appointment_sync_procedure()
    {
        var start = new DateTimeOffset(2026, 4, 2, 9, 0, 0, TimeSpan.FromHours(3));
        var end = new DateTimeOffset(2026, 4, 2, 9, 30, 0, TimeSpan.FromHours(3));
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var row = new CorePullAppointmentRow(
            0,
            "m1",
            null,
            "prov-1",
            "pat-1",
            "type-1",
            "loc-1",
            "Cleaning",
            "booked",
            "notes",
            start,
            end);

        using var command = new Microsoft.Data.SqlClient.SqlCommand();
        SqlCorePullAppointmentApplicator.AddParameters(command, customerId, row);

        Assert.Equal(customerId, command.Parameters["@CustomerId"].Value);
        Assert.Equal("m1", command.Parameters["@MobileId"].Value);
        Assert.Equal((byte)0, command.Parameters["@Operation"].Value);
        Assert.Equal("pat-1", command.Parameters["@PatientMobileId"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@CoreId"].Value);
        Assert.Equal("prov-1", command.Parameters["@ProviderId"].Value);
        Assert.Equal("Cleaning", command.Parameters["@Subject"].Value);
        Assert.Equal(start, command.Parameters["@StartTime"].Value);
        Assert.Equal(end, command.Parameters["@EndTime"].Value);
    }

    [Fact]
    public async Task Two_created_appointments_are_applied_as_separate_one_row_calls()
    {
        var applicator = new RecordingAppointmentApplicator();
        var handler = new CorePullAppointmentTableHandler(applicator, NullLogger<CorePullAppointmentTableHandler>.Instance);
        var context = AppointmentContext(created: [Appointment("m1"), Appointment("m2")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Equal(2, applicator.Calls.Count);
        Assert.All(applicator.Calls, call => Assert.Equal(context.CustomerId, call.CustomerId));
        Assert.Equal(["m1", "m2"], applicator.Calls.Select(call => call.Row.MobileId).ToArray());
        Assert.All(applicator.Calls, call => Assert.Equal(CorePullAppointmentBatch.Create, call.Row.Operation));
        Assert.Equal(2, context.CreatedCount);
        Assert.Empty(context.Errors);
        Assert.Empty(context.Conflicts);
    }

    [Fact]
    public void Prepare_does_not_send_duplicate_rows()
    {
        var changes = new SyncTableChanges
        {
            Created = [Appointment("m1"), Appointment("m1")],
            Updated = [Appointment("m2", coreId: " "), Appointment("m3", coreId: "9"), Appointment("m4", coreId: "9")],
        };

        var preparation = CorePullAppointmentBatch.Prepare(changes);

        Assert.Equal(["m1", "m2", "m3"], preparation.Rows.Select(row => row.MobileId).ToArray());
        Assert.Null(preparation.Rows[1].CoreId);
        Assert.Equal("9", preparation.Rows[2].CoreId);
        Assert.Equal(2, preparation.Rejections.Count);
        Assert.All(preparation.Rejections, rejection => Assert.Equal("DUPLICATE_ROW", rejection.Code));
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
        table.Rows.Add("m2", "7", (byte)1, false, "NOT_FOUND", "Appointment was not found.");
        using var reader = table.CreateDataReader();

        var results = await SqlCorePullAppointmentApplicator.ReadResultsAsync(reader, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.True(results[0].Succeeded);
        Assert.Equal("42", results[0].CoreId);
        Assert.False(results[1].Succeeded);
        Assert.Equal("NOT_FOUND", results[1].ErrorCode);
    }

    [Fact]
    public async Task Not_found_update_is_acked_as_an_error()
    {
        var applicator = new RecordingAppointmentApplicator
        {
            ResultFor = row => new CorePullAppointmentApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "NOT_FOUND",
                "Appointment was not found."),
        };
        var handler = new CorePullAppointmentTableHandler(applicator, NullLogger<CorePullAppointmentTableHandler>.Instance);
        var context = AppointmentContext(updated: [Appointment("m1", coreId: "15")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        var error = Assert.Single(context.Errors);
        Assert.Equal("NOT_FOUND", error.Code);
        Assert.Empty(context.Conflicts);
    }

    [Fact]
    public async Task Conflict_is_acked_separately_from_errors()
    {
        var applicator = new RecordingAppointmentApplicator
        {
            ResultFor = row => new CorePullAppointmentApplyResult(
                row.MobileId,
                "15",
                row.Operation,
                false,
                "CONFLICT",
                "mobile id already bound"),
        };
        var handler = new CorePullAppointmentTableHandler(applicator, NullLogger<CorePullAppointmentTableHandler>.Instance);
        var context = AppointmentContext(created: [Appointment("m1")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(context.Errors);
        var conflict = Assert.Single(context.Conflicts);
        Assert.Equal("CONFLICT", conflict.Code);
    }

    [Fact]
    public async Task Per_row_sql_exception_continues_with_apply_failed()
    {
        var applicator = new RecordingAppointmentApplicator
        {
            ResultFor = row => row.MobileId == "m1"
                ? throw new InvalidOperationException("SQL failed for m1")
                : new CorePullAppointmentApplyResult(row.MobileId, "2", row.Operation, true, null, null),
        };
        var handler = new CorePullAppointmentTableHandler(applicator, NullLogger<CorePullAppointmentTableHandler>.Instance);
        var context = AppointmentContext(created: [Appointment("m1"), Appointment("m2")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Equal(1, context.CreatedCount);
        var error = Assert.Single(context.Errors);
        Assert.Equal("APPLY_FAILED", error.Code);
        Assert.Equal("m1", error.MobileId);
    }

    private static CorePullSyncContext AppointmentContext(
        IReadOnlyList<JsonElement>? created = null,
        IReadOnlyList<JsonElement>? updated = null) =>
        new()
        {
            CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73"),
            Batch = new CorePullResponse
            {
                Changes =
                {
                    ["appointments"] = new SyncTableChanges
                    {
                        Created = [.. created ?? []],
                        Updated = [.. updated ?? []],
                    },
                },
            },
        };

    private static JsonElement Appointment(string mobileId, string? coreId = null)
    {
        var core = coreId is null ? "" : $""" ,"core_id":"{coreId}" """;
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"{{core}}}""");
        return document.RootElement.Clone();
    }

    private sealed class RecordingAppointmentApplicator : ICorePullAppointmentApplicator
    {
        public List<(Guid CustomerId, CorePullAppointmentRow Row)> Calls { get; } = [];

        public Func<CorePullAppointmentRow, CorePullAppointmentApplyResult>? ResultFor { get; init; }

        public Task<CorePullAppointmentApplyResult> ApplyAsync(
            Guid customerId,
            CorePullAppointmentRow row,
            CancellationToken cancellationToken)
        {
            Calls.Add((customerId, row));
            return Task.FromResult(
                ResultFor?.Invoke(row)
                ?? new CorePullAppointmentApplyResult(
                    row.MobileId,
                    row.CoreId ?? "core-" + row.MobileId,
                    row.Operation,
                    true,
                    null,
                    null));
        }
    }
}
