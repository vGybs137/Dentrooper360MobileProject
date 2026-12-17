using Clinic.Contracts.Sync.Core.Push.Titles;
using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.FirstSync.Validation;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Titles;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class CorePushFlushSizeTests
{
    [Fact]
    public async Task IncrementalPush_FlushesEvery250Rows()
    {
        int[] batches = await FlushTitlesAsync(rowCount: 251, preferBulkPersist: false);

        Assert.Equal([CorePushSyncTableHandlerBase<CorePushTitlePayload, CorePushTitleSyncEntity>.IncrementalFlushSize, 1], batches);
    }

    [Fact]
    public async Task FirstSync_FlushesAtMeasuredBulkSize()
    {
        int bulk = CorePushSyncTableHandlerBase<CorePushTitlePayload, CorePushTitleSyncEntity>.FirstSyncFlushSize;
        Assert.Equal(CoreFirstSyncRequestPayloadValidator.MaxRecordCount, bulk);

        int[] withinOneFlush = await FlushTitlesAsync(rowCount: bulk, preferBulkPersist: true);
        int[] spillsOneRow = await FlushTitlesAsync(rowCount: bulk + 1, preferBulkPersist: true);

        Assert.Equal([bulk], withinOneFlush);
        Assert.Equal([bulk, 1], spillsOneRow);
    }

    private static async Task<int[]> FlushTitlesAsync(int rowCount, bool preferBulkPersist)
    {
        var repository = new CountingTitleRepository();
        var handler = new CorePushTitleTableHandler(new CorePushTitlePayloadValidator(), repository);
        var created = new List<JsonElement>(rowCount);
        for (int index = 0; index < rowCount; index++)
        {
            using var document = JsonDocument.Parse(
                $$"""{"core_id":"t-{{index}}","created_at":"2026-01-01T00:00:00Z","name_en":"Title"}""");
            created.Add(document.RootElement.Clone());
        }

        var context = new CorePushSyncContext
        {
            CustomerId = Guid.NewGuid(),
            BatchId = Guid.NewGuid(),
            SyncTimestamp = DateTimeOffset.UtcNow,
            PreferBulkPersist = preferBulkPersist,
            Changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase)
            {
                [SyncTableNames.Titles] = new() { Created = created }
            }
        };

        await handler.ProcessAsync(context, CancellationToken.None);

        Assert.Empty(context.Results.Errors);
        return [.. repository.BatchSizes];
    }

    private sealed class CountingTitleRepository : ICorePushSyncTableRepository<CorePushTitleSyncEntity>
    {
        public List<int> BatchSizes { get; } = [];

        public Task ApplyAsync(
            CorePushSyncContext context,
            List<CorePushTitleSyncEntity> syncEntities,
            CancellationToken cancellationToken = default)
        {
            BatchSizes.Add(syncEntities.Count);
            return Task.CompletedTask;
        }
    }
}
