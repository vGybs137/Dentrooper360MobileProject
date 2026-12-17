using System.Text.Json;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;

public interface ICoreFirstSyncTableHandler
{
    string TableName { get; }

    string ProcedureName { get; }

    /// <summary>
    /// Reads the next page after <paramref name="afterKey"/>. A null key starts at the first row.
    /// </summary>
    Task<IReadOnlyList<JsonElement>> ReadPageAsync(
        string? afterKey,
        int limit,
        CancellationToken cancellationToken);
}
