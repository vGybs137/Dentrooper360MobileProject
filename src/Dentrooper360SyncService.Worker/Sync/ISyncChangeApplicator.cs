using System.Text.Json;

namespace Dentrooper360SyncService.Sync;

public interface ISyncChangeApplicator
{
    Task<ApplySyncChangeResult> ApplyAsync(
        Guid customerId,
        string table,
        string operation,
        JsonElement payload,
        string? mobileId,
        string? coreId,
        CancellationToken cancellationToken);
}
