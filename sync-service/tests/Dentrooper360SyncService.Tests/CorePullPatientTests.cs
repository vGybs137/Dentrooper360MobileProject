using System.Data;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CorePullPatientTests
{
    [Fact]
    public void Missing_or_legacy_author_is_rejected_before_apply()
    {
        var missing = CorePullPatientBatch.Prepare(new SyncTableChanges
        {
            Created = [JsonDocument.Parse("""{"mobile_id":"m1","operation_id":"11111111-1111-1111-1111-111111111111"}""").RootElement.Clone()],
        });
        var legacy = CorePullPatientBatch.Prepare(new SyncTableChanges
        {
            Created = [JsonDocument.Parse("""{"mobile_id":"m2","operator_core_id":"-1","operation_id":"11111111-1111-1111-1111-111111111111"}""").RootElement.Clone()],
        });

        Assert.Empty(missing.Rows);
        Assert.Equal("AUTHOR_REQUIRED", Assert.Single(missing.Rejections).Code);
        Assert.Empty(legacy.Rows);
        Assert.Equal("AUTHOR_REQUIRED", Assert.Single(legacy.Rejections).Code);
    }

    [Fact]
    public void Scalar_parameters_match_patient_sync_procedure()
    {
        var fileDate = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var row = new CorePullPatientRow(0, "op-1", "m1", null, "p1", "USD", true, fileDate, "walk-in", 25);

        using var command = new Microsoft.Data.SqlClient.SqlCommand();
        SqlCorePullPatientApplicator.AddParameters(command, customerId, row);

        Assert.Equal(customerId, command.Parameters["@CustomerId"].Value);
        Assert.Equal("m1", command.Parameters["@MobileId"].Value);
        Assert.Equal((byte)0, command.Parameters["@Operation"].Value);
        Assert.Equal("p1", command.Parameters["@PersonMobileId"].Value);
        Assert.Equal(DBNull.Value, command.Parameters["@CoreId"].Value);
        Assert.Equal(true, command.Parameters["@IsVip"].Value);
        Assert.Equal(fileDate, command.Parameters["@FileDate"].Value);
        Assert.Equal(25, command.Parameters["@Balance"].Value);
    }

    [Fact]
    public async Task Two_created_patients_are_applied_as_separate_one_row_calls()
    {
        var applicator = new RecordingPatientApplicator();
        var handler = new CorePullPatientTableHandler(applicator, NullLogger<CorePullPatientTableHandler>.Instance);
        var context = PatientContext(created: [Patient("m1", "p1"), Patient("m2", "p2")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        Assert.Equal(0, context.CreatedCount);
        Assert.Equal(2, context.Errors.Count);
        Assert.All(context.Errors, error => Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code));
        Assert.Empty(context.Conflicts);
    }

    [Fact]
    public void Prepare_does_not_send_duplicate_rows()
    {
        var changes = new SyncTableChanges
        {
            Created = [Patient("m1"), Patient("m1")],
            Updated = [Patient("m2", coreId: " "), Patient("m3", coreId: "9"), Patient("m4", coreId: "9")],
        };

        var preparation = CorePullPatientBatch.Prepare(changes);

        Assert.Empty(preparation.Rows);
        Assert.Equal(2, preparation.Rejections.Count(rejection => rejection.Code == "DUPLICATE_ROW"));
        Assert.Equal(3, preparation.Rejections.Count(rejection => rejection.Code == "CORE_APPLY_ATTRIBUTION_PENDING"));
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
        table.Rows.Add("m2", "7", (byte)1, false, "NOT_FOUND", "Patient was not found.");
        using var reader = table.CreateDataReader();

        var results = await SqlCorePullPatientApplicator.ReadResultsAsync(reader, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.True(results[0].Succeeded);
        Assert.Equal("42", results[0].CoreId);
        Assert.False(results[1].Succeeded);
        Assert.Equal("NOT_FOUND", results[1].ErrorCode);
    }

    [Fact]
    public async Task Not_found_update_is_acked_as_an_error()
    {
        var applicator = new RecordingPatientApplicator
        {
            ResultFor = row => new CorePullPatientApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "NOT_FOUND",
                "Patient was not found."),
        };
        var handler = new CorePullPatientTableHandler(applicator, NullLogger<CorePullPatientTableHandler>.Instance);
        var context = PatientContext(updated: [Patient("m1", coreId: "15")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        var error = Assert.Single(context.Errors);
        Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code);
        Assert.Empty(context.Conflicts);
    }

    [Fact]
    public async Task Conflict_is_acked_separately_from_errors()
    {
        var applicator = new RecordingPatientApplicator
        {
            ResultFor = row => new CorePullPatientApplyResult(
                row.MobileId,
                "15",
                row.Operation,
                false,
                "CONFLICT",
                "mobile id already bound"),
        };
        var handler = new CorePullPatientTableHandler(applicator, NullLogger<CorePullPatientTableHandler>.Instance);
        var context = PatientContext(created: [Patient("m1")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        var error = Assert.Single(context.Errors);
        Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code);
        Assert.Empty(context.Conflicts);
    }

    [Fact]
    public async Task Per_row_sql_exception_continues_with_apply_failed()
    {
        var applicator = new RecordingPatientApplicator
        {
            ResultFor = row => row.MobileId == "m1"
                ? throw new InvalidOperationException("SQL failed for m1")
                : new CorePullPatientApplyResult(row.MobileId, "2", row.Operation, true, null, null),
        };
        var handler = new CorePullPatientTableHandler(applicator, NullLogger<CorePullPatientTableHandler>.Instance);
        var context = PatientContext(created: [Patient("m1"), Patient("m2")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        Assert.Equal(0, context.CreatedCount);
        Assert.Equal(2, context.Errors.Count);
        Assert.All(context.Errors, error => Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code));
    }

    private static CorePullSyncContext PatientContext(
        IReadOnlyList<JsonElement>? created = null,
        IReadOnlyList<JsonElement>? updated = null) =>
        new()
        {
            CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73"),
            Batch = new CorePullResponse
            {
                Changes =
                {
                    ["patients"] = new SyncTableChanges
                    {
                        Created = [.. created ?? []],
                        Updated = [.. updated ?? []],
                    },
                },
            },
        };

    private static JsonElement Patient(string mobileId, string? personId = null, string? coreId = null)
    {
        var extras = "";
        if (personId is not null)
        {
            extras += $""" ,"person_id":"{personId}" """;
        }

        if (coreId is not null)
        {
            extras += $""" ,"core_id":"{coreId}" """;
        }

        extras += """ ,"operator_core_id":"43","operation_id":"11111111-1111-1111-1111-111111111111" """;
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"{{extras}}}""");
        return document.RootElement.Clone();
    }

    private sealed class RecordingPatientApplicator : ICorePullPatientApplicator
    {
        public List<(Guid CustomerId, CorePullPatientRow Row)> Calls { get; } = [];

        public Func<CorePullPatientRow, CorePullPatientApplyResult>? ResultFor { get; init; }

        public Task<CorePullPatientApplyResult> ApplyAsync(
            Guid customerId,
            CorePullPatientRow row,
            CancellationToken cancellationToken)
        {
            Calls.Add((customerId, row));
            return Task.FromResult(
                ResultFor?.Invoke(row)
                ?? new CorePullPatientApplyResult(
                    row.MobileId,
                    row.CoreId ?? "core-" + row.MobileId,
                    row.Operation,
                    true,
                    null,
                    null));
        }
    }
}
