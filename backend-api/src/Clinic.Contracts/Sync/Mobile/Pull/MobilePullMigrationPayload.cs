using System.Text.Json.Serialization;

namespace Clinic.Contracts.Sync.Mobile.Pull;

public sealed class MobilePullMigrationPayload
{
    [JsonPropertyName("from")]
    public int From { get; init; }

    [JsonPropertyName("tables")]
    public IReadOnlyList<string> Tables { get; init; } = [];

    [JsonPropertyName("columns")]
    public IReadOnlyList<MobilePullMigrationColumnPayload> Columns { get; init; } = [];
}

public sealed class MobilePullMigrationColumnPayload
{
    [JsonPropertyName("table")]
    public string? Table { get; init; }

    [JsonPropertyName("columns")]
    public IReadOnlyList<string> Columns { get; init; } = [];
}
