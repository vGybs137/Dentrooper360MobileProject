using System.Text.Json;

namespace Clinic.Contracts.Sync.Common;

public sealed class SyncTableChanges
{
    public List<JsonElement> Created { get; init; } = [];

    public List<JsonElement> Updated { get; init; } = [];

    public List<JsonElement> Deleted { get; init; } = [];
}
