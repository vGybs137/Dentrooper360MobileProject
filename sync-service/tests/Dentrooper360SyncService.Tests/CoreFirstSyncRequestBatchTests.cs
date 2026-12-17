using System.Text.Json;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CoreFirstSyncRequestBatchTests
{
    [Fact]
    public void TryAdd_StopsWhenTheNextRowWouldExceedTheByteBudget()
    {
        var batch = new CoreFirstSyncRequestBatch(maxRows: 10, maxBytes: 100);
        Assert.True(batch.TryAdd("persons", Row("""{"core_id":"1"}""")));
        Assert.False(batch.TryAdd("persons", Row($$"""{"core_id":"{{new string('x', 200)}}"}""")));
        Assert.Equal(1, batch.RowCount);
    }

    [Fact]
    public void TryAdd_AcceptsOneOversizedRowSoTheTableCanAdvance()
    {
        var batch = new CoreFirstSyncRequestBatch(maxRows: 10, maxBytes: 100);
        Assert.True(batch.TryAdd("persons", Row($$"""{"core_id":"{{new string('x', 200)}}"}""")));
        Assert.Equal(1, batch.RowCount);
    }

    [Fact]
    public void TryAdd_StopsAtTheRowBudget()
    {
        var batch = new CoreFirstSyncRequestBatch(maxRows: 2, maxBytes: 100_000);
        Assert.True(batch.TryAdd("persons", Row("""{"core_id":"1"}""")));
        Assert.True(batch.TryAdd("persons", Row("""{"core_id":"2"}""")));
        Assert.False(batch.TryAdd("providers", Row("""{"core_id":"3"}""")));
        Assert.Equal(["persons"], batch.CopyChanges().Keys.ToArray());
    }

    private static JsonElement Row(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
