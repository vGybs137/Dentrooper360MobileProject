using System.Text.Json;

namespace Clinic.Sync.Common.Records;

public sealed class SyncTableChanges
{
    public List<JsonElement> Created { get; init; } = [];

    public List<JsonElement> Updated { get; init; } = [];

    public List<JsonElement> Deleted { get; init; } = [];
}
