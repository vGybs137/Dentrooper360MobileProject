using System.Text.Json;

namespace Clinic.Sync.Core.Push.Records;

public sealed class CorePushTableChanges
{
    public List<JsonElement> Created { get; init; } = [];

    public List<JsonElement> Updated { get; init; } = [];

    public List<JsonElement> Deleted { get; init; } = [];
}
