using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public sealed class CoreAuthPersistedRefresh
{
    [JsonPropertyName("refresh_token")]
    public required string RefreshToken { get; init; }

    [JsonPropertyName("customer_id")]
    public required Guid CustomerId { get; init; }

    [JsonPropertyName("product_id")]
    public required string ProductId { get; init; }
}
