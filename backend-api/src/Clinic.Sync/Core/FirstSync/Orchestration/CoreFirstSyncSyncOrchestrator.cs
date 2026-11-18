using Clinic.Sync.Common.Records;
using Clinic.Sync.Core.FirstSync.Context;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Orchestration;

namespace Clinic.Sync.Core.FirstSync.Orchestration;

/// <summary>
/// Adapts the flat first-sync payload into the core push table pipeline.
/// Persistence still uses the push apply path in this phase; bulk insert repos replace it next.
/// </summary>
public sealed class CoreFirstSyncSyncOrchestrator(ICorePushSyncOrchestrator corePushOrchestrator)
    : ICoreFirstSyncSyncOrchestrator
{
    private readonly ICorePushSyncOrchestrator _corePushOrchestrator = corePushOrchestrator;

    public async Task HandleAsync(CoreFirstSyncSyncContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var pushContext = new CorePushSyncContext
        {
            BatchId = context.BatchId,
            CustomerId = context.CustomerId,
            SyncTimestamp = context.SyncTimestamp,
            LastModifiedCursor = context.LastModifiedCursor,
            Changes = ToCreatedOnlyChanges(context.Changes),
            Results = context.Results
        };

        await _corePushOrchestrator.HandleAsync(pushContext, cancellationToken);
        context.LastModifiedCursor = pushContext.LastModifiedCursor;
    }

    private static Dictionary<string, SyncTableChanges> ToCreatedOnlyChanges(
        Dictionary<string, List<System.Text.Json.JsonElement>> changes)
    {
        Dictionary<string, SyncTableChanges> pushChanges = new(StringComparer.OrdinalIgnoreCase);

        foreach ((string tableName, List<System.Text.Json.JsonElement> records) in changes)
        {
            if (records is null || records.Count == 0)
                continue;

            pushChanges[tableName] = new SyncTableChanges
            {
                Created = records
            };
        }

        return pushChanges;
    }
}
