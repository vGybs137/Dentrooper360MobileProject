using System.Data;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CorePullPersonTests
{
    [Fact]
    public void Missing_or_legacy_author_is_rejected_before_apply()
    {
        var missing = CorePullPersonBatch.Prepare(new SyncTableChanges
        {
            Created = [JsonDocument.Parse("""{"mobile_id":"m1","operation_id":"11111111-1111-1111-1111-111111111111"}""").RootElement.Clone()],
        });
        var legacy = CorePullPersonBatch.Prepare(new SyncTableChanges
        {
            Created = [JsonDocument.Parse("""{"mobile_id":"m2","operator_core_id":"-1","operation_id":"11111111-1111-1111-1111-111111111111"}""").RootElement.Clone()],
        });

        Assert.Empty(missing.Rows);
        Assert.Equal("AUTHOR_REQUIRED", Assert.Single(missing.Rejections).Code);
        Assert.Empty(legacy.Rows);
        Assert.Equal("AUTHOR_REQUIRED", Assert.Single(legacy.Rejections).Code);
    }

    [Fact]
    public void Scalar_parameters_match_person_sync_procedure()
    {
        var birth = new DateTime(1990, 4, 2);
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var row = new CorePullPersonRow(
            0,
            "op-1",
            "m1",
            null,
            "g",
            null,
            null,
            "Ada",
            "Pat",
            "Lovelace",
            birth,
            "Street",
            "US",
            "555",
            "ada@example.com",
            null,
            null);

        using var command = new Microsoft.Data.SqlClient.SqlCommand();
        SqlCorePullPersonApplicator.AddParameters(command, customerId, row);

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
    public async Task Two_created_persons_are_applied_as_separate_one_row_calls()
    {
        var applicator = new RecordingPersonApplicator();
        var handler = new CorePullPersonTableHandler(applicator, NullLogger<CorePullPersonTableHandler>.Instance);
        var context = new CorePullSyncContext
        {
            CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73"),
            Batch = new CorePullResponse
            {
                Changes =
                {
                    ["persons"] = new SyncTableChanges
                    {
                        Created = [Person("m1"), Person("m2")],
                    },
                },
            },
        };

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
            Created = [Person("m1"), Person("m1")],
            Updated = [Person("m2", " "), Person("m3", "9"), Person("m4", "9")],
        };

        var preparation = CorePullPersonBatch.Prepare(changes);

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
        table.Rows.Add("m2", "7", (byte)1, false, "NOT_FOUND", "Person was not found.");
        using var reader = table.CreateDataReader();

        var results = await SqlCorePullPersonApplicator.ReadResultsAsync(reader, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Equal("m1", results[0].MobileId);
        Assert.Equal("42", results[0].CoreId);
        Assert.Equal(CorePullPersonBatch.Create, results[0].Operation);
        Assert.True(results[0].Succeeded);
        Assert.Null(results[0].ErrorCode);
        Assert.Equal("m2", results[1].MobileId);
        Assert.False(results[1].Succeeded);
        Assert.Equal("NOT_FOUND", results[1].ErrorCode);
        Assert.Equal("Person was not found.", results[1].ErrorMessage);
    }

    [Fact]
    public async Task Not_found_update_is_acked_as_an_error()
    {
        var applicator = new RecordingPersonApplicator
        {
            ResultFor = row => new CorePullPersonApplyResult(
                row.MobileId,
                row.CoreId,
                row.Operation,
                false,
                "NOT_FOUND",
                "Person was not found."),
        };
        var handler = new CorePullPersonTableHandler(applicator, NullLogger<CorePullPersonTableHandler>.Instance);
        var context = PersonContext(updated: [Person("m1", "15")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        Assert.Equal(0, context.UpdatedCount);
        Assert.Empty(context.Conflicts);
        var error = Assert.Single(context.Errors);
        Assert.Equal("m1", error.MobileId);
        Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code);
    }

    [Fact]
    public async Task Conflict_is_acked_separately_from_errors()
    {
        var applicator = new RecordingPersonApplicator
        {
            ResultFor = row => new CorePullPersonApplyResult(
                row.MobileId,
                "15",
                row.Operation,
                false,
                "CONFLICT",
                "mobile id already bound"),
        };
        var handler = new CorePullPersonTableHandler(applicator, NullLogger<CorePullPersonTableHandler>.Instance);
        var context = PersonContext(created: [Person("m1")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        Assert.Equal(0, context.CreatedCount);
        var error = Assert.Single(context.Errors);
        Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code);
        Assert.Empty(context.Conflicts);
    }

    [Fact]
    public async Task Per_row_sql_exception_continues_with_apply_failed()
    {
        var applicator = new RecordingPersonApplicator
        {
            ResultFor = row => row.MobileId == "m1"
                ? throw new InvalidOperationException("SQL failed for m1")
                : new CorePullPersonApplyResult(row.MobileId, "2", row.Operation, true, null, null),
        };
        var handler = new CorePullPersonTableHandler(applicator, NullLogger<CorePullPersonTableHandler>.Instance);
        var context = PersonContext(created: [Person("m1"), Person("m2")]);

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(applicator.Calls);
        Assert.Equal(0, context.CreatedCount);
        Assert.Equal(2, context.Errors.Count);
        Assert.All(context.Errors, error => Assert.Equal("CORE_APPLY_ATTRIBUTION_PENDING", error.Code));
        Assert.Empty(context.Conflicts);
    }

    private static CorePullSyncContext PersonContext(
        IReadOnlyList<JsonElement>? created = null,
        IReadOnlyList<JsonElement>? updated = null) =>
        new()
        {
            CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73"),
            Batch = new CorePullResponse
            {
                Changes =
                {
                    ["persons"] = new SyncTableChanges
                    {
                        Created = [.. created ?? []],
                        Updated = [.. updated ?? []],
                    },
                },
            },
        };

    private static JsonElement Person(string mobileId, string? coreId = null)
    {
        var core = coreId is null ? "" : $""" ,"core_id":"{coreId}" """;
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"{{core}},"operator_core_id":"43","operation_id":"11111111-1111-1111-1111-111111111111"}""");
        return document.RootElement.Clone();
    }

    private sealed class RecordingPersonApplicator : ICorePullPersonApplicator
    {
        public List<(Guid CustomerId, CorePullPersonRow Row)> Calls { get; } = [];

        public Func<CorePullPersonRow, CorePullPersonApplyResult>? ResultFor { get; init; }

        public Task<CorePullPersonApplyResult> ApplyAsync(
            Guid customerId,
            CorePullPersonRow row,
            CancellationToken cancellationToken)
        {
            Calls.Add((customerId, row));
            return Task.FromResult(
                ResultFor?.Invoke(row)
                ?? new CorePullPersonApplyResult(
                    row.MobileId,
                    row.CoreId ?? "core-" + row.MobileId,
                    row.Operation,
                    true,
                    null,
                    null));
        }
    }
}
