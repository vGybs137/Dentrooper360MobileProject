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
    public void Scalar_parameters_match_person_sync_procedure()
    {
        var birth = new DateTime(1990, 4, 2);
        var customerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
        var row = new CorePullPersonRow(
            0,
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

        Assert.Equal(2, applicator.Calls.Count);
        Assert.All(applicator.Calls, call => Assert.Equal(context.CustomerId, call.CustomerId));
        Assert.Equal(["m1", "m2"], applicator.Calls.Select(call => call.Row.MobileId).ToArray());
        Assert.All(applicator.Calls, call => Assert.Equal(CorePullPersonBatch.Create, call.Row.Operation));
        Assert.Equal(2, context.CreatedCount);
        Assert.Collection(
            context.Created,
            created =>
            {
                Assert.Equal("m1", created.MobileId);
                Assert.Equal("core-m1", created.CoreId);
            },
            created =>
            {
                Assert.Equal("m2", created.MobileId);
                Assert.Equal("core-m2", created.CoreId);
            });
        Assert.Empty(context.Errors);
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

        Assert.Equal(["m1", "m2", "m3"], preparation.Rows.Select(row => row.MobileId).ToArray());
        Assert.Null(preparation.Rows[1].CoreId);
        Assert.Equal("9", preparation.Rows[2].CoreId);
        Assert.Equal(2, preparation.Rejections.Count);
        Assert.All(preparation.Rejections, rejection => Assert.Equal("DUPLICATE_ROW", rejection.Code));
        Assert.Equal("m1", preparation.Rejections[0].MobileId);
        Assert.Equal("m4", preparation.Rejections[1].MobileId);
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

        Assert.Equal(0, context.UpdatedCount);
        Assert.Empty(context.Conflicts);
        var error = Assert.Single(context.Errors);
        Assert.Equal("m1", error.MobileId);
        Assert.Equal("15", error.CoreId);
        Assert.Equal("NOT_FOUND", error.Code);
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

        Assert.Equal(0, context.CreatedCount);
        Assert.Empty(context.Errors);
        var conflict = Assert.Single(context.Conflicts);
        Assert.Equal("m1", conflict.MobileId);
        Assert.Equal("15", conflict.CoreId);
        Assert.Equal("CONFLICT", conflict.Code);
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

        Assert.Equal(1, context.CreatedCount);
        Assert.Equal("m2", Assert.Single(context.Created).MobileId);
        var error = Assert.Single(context.Errors);
        Assert.Equal("m1", error.MobileId);
        Assert.Equal("APPLY_FAILED", error.Code);
        Assert.Equal("SQL failed for m1", error.Message);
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
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"{{core}}}""");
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
