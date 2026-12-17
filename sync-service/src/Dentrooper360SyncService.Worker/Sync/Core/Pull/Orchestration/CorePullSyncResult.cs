using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Orchestration;

public sealed record CorePullSyncResult(
    bool Succeeded,
    bool HasChanges,
    CorePullSyncContext? Context,
    string? ErrorMessage);
