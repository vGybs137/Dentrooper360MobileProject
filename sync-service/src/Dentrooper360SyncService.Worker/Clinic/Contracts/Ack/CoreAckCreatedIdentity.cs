using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;

public sealed class CoreAckCreatedIdentity
{
    [JsonPropertyName("operation_id")]
    public string? OperationId { get; init; }

    [JsonPropertyName("table")]
    public string? Table { get; init; }

    [JsonPropertyName("mobile_id")]
    public string? MobileId { get; init; }

    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }
}
