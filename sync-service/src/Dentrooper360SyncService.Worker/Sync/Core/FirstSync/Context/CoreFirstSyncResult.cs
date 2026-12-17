using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;

public sealed record CoreFirstSyncResult(
    bool Succeeded,
    bool HasChanges,
    int PostedCount,
    CoreFirstSyncResponse? LastResponse,
    string? ErrorMessage);
