using Dentrooper360SyncService.Clinic;

namespace Dentrooper360SyncService.Sync.Core.Push.Context;

public sealed record CorePushSyncResult(
    bool Succeeded,
    bool HasChanges,
    Guid? BatchId,
    int ClaimedCount,
    CorePushResponse? Response,
    string? ErrorMessage);
