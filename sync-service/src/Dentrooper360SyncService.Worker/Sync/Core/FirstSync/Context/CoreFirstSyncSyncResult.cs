using Dentrooper360SyncService.Clinic;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.Context;

public sealed record CoreFirstSyncSyncResult(
    bool Succeeded,
    bool HasChanges,
    int PostedCount,
    CoreFirstSyncResponse? LastResponse,
    string? ErrorMessage);
