using Clinic.Contracts.Sync.Common;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Core.FirstSync.Context;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Orchestration;

namespace Clinic.Sync.Core.FirstSync.Orchestration;

/// <summary>
/// Adapts the flat first-sync payload into the core push table pipeline with bulk persistence.
/// </summary>
public sealed class CoreFirstSyncOrchestrator(ICorePushSyncOrchestrator corePushOrchestrator)
    : ICoreFirstSyncOrchestrator
{
    private readonly ICorePushSyncOrchestrator _corePushOrchestrator = corePushOrchestrator;

    public async Task HandleAsync(CoreFirstSyncContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var pushContext = new CorePushSyncContext
        {
            BatchId = context.BatchId,
            CustomerId = context.CustomerId,
            SyncTimestamp = context.SyncTimestamp,
            LastModifiedCursor = context.LastModifiedCursor,
            Changes = ToCreatedOnlyChanges(context.Changes),
            Results = context.Results,
            PreferBulkPersist = true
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
