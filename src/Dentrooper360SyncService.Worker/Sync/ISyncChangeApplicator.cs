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

    Task<IReadOnlyList<PersonSyncApplyResult>> ApplyPersonsAsync(
        Guid customerId,
        IReadOnlyList<PersonSyncRow> rows,
        CancellationToken cancellationToken);
}
