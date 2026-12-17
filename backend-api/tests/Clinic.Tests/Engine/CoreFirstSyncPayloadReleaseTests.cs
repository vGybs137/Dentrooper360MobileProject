using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Orchestration;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class CoreFirstSyncPayloadReleaseTests
{
    [Fact]
    public async Task FirstSync_DropsEachTablePayloadAfterThatTablePersists()
    {
        using var document = JsonDocument.Parse("""{"core_id":"1"}""");
        JsonElement row = document.RootElement.Clone();
        List<JsonElement> persons = [row];
        List<JsonElement> patients = [row.Clone()];
        var personsHandler = new RecordingHandler(SyncTableNames.Persons);
        var patientsHandler = new RecordingHandler(SyncTableNames.Patients);
        var orchestrator = new CorePushSyncOrchestrator([personsHandler, patientsHandler]);
        var context = new CorePushSyncContext
        {
            PreferBulkPersist = true,
            Changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase)
            {
                [SyncTableNames.Persons] = new() { Created = persons },
                [SyncTableNames.Patients] = new() { Created = patients },
            },
        };

        await orchestrator.HandleAsync(context, CancellationToken.None);

        Assert.Equal(1, personsHandler.Seen);
        Assert.Equal(0, patientsHandler.RowsStillHeldFor(SyncTableNames.Persons, context));
        Assert.Empty(persons);
        Assert.Empty(patients);
    }

    [Fact]
    public async Task IncrementalPush_KeepsThePayloadAfterPersist()
    {
        using var document = JsonDocument.Parse("""{"core_id":"1"}""");
        List<JsonElement> titles = [document.RootElement.Clone()];
        var orchestrator = new CorePushSyncOrchestrator([new RecordingHandler(SyncTableNames.Titles)]);
        var context = new CorePushSyncContext
        {
            PreferBulkPersist = false,
            Changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase)
            {
                [SyncTableNames.Titles] = new() { Created = titles },
            },
        };

        await orchestrator.HandleAsync(context, CancellationToken.None);

        Assert.Single(titles);
    }

    private sealed class RecordingHandler(string tableName) : ICorePushSyncTableHandler
    {
        public string TableName { get; } = tableName;

        public int Seen { get; private set; }

        public Task ProcessAsync(CorePushSyncContext context, CancellationToken cancellationToken)
        {
            Seen = context.Changes[TableName].Created.Count;
            return Task.CompletedTask;
        }

        public int RowsStillHeldFor(string tableName, CorePushSyncContext context) =>
            context.Changes[tableName].Created.Count;
    }
}
