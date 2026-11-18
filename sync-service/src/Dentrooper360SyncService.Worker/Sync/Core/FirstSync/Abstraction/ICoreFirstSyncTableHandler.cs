using System.Text.Json;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.Abstraction;

public interface ICoreFirstSyncTableHandler
{
    string TableName { get; }

    string ProcedureName { get; }

    Task<IReadOnlyList<JsonElement>> ReadPageAsync(
        int offset,
        int limit,
        CancellationToken cancellationToken);
}
