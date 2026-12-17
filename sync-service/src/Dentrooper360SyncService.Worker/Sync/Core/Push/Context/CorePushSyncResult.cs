using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;

namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Context;

public sealed record CorePushSyncResult(
    bool Succeeded,
    bool HasChanges,
    Guid? BatchId,
    int ClaimedCount,
    CorePushResponse? Response,
    string? ErrorMessage);
