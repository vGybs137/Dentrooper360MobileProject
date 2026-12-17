namespace Dentrooper360SyncService.Worker.Sync.Core.Ack.Orchestration;

public sealed record CoreAckSyncResult(bool Succeeded, string? ErrorMessage);
