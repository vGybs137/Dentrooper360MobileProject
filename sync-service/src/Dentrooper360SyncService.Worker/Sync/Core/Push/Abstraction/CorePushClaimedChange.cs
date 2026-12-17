using System.Text.Json;

namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Abstraction;

public sealed record CorePushClaimedChange(byte Operation, JsonElement Payload);
