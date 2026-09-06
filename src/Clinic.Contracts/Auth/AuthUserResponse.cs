using System.Text.Json.Serialization;

namespace Clinic.Contracts.Auth;

public sealed class AuthUserResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("full_name")]
    public required string FullName { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("currency_symbol")]
    public string? CurrencySymbol { get; init; }

    [JsonPropertyName("color")]
    public int? Color { get; init; }

    [JsonPropertyName("starting_hour")]
    public required string StartingHour { get; init; }

    [JsonPropertyName("ending_hour")]
    public required string EndingHour { get; init; }
}
