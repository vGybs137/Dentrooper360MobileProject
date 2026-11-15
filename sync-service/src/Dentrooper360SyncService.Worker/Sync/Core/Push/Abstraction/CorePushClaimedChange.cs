using System.Text.Json;

namespace Dentrooper360SyncService.Sync.Core.Push.Abstraction;

public sealed record CorePushClaimedChange(byte Operation, JsonElement Payload);
