using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Management.Configuration.Security;

/// <summary>
/// Best-effort <c>POST /api/auth/logout</c> for a stored Core refresh credential.
/// Local credential reset still proceeds when this call fails.
/// </summary>
public static class CoreSessionRevoker
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static async Task<bool> TryRevokeAsync(
        string directory,
        string? clinicApiUrl,
        CancellationToken cancellationToken = default,
        HttpMessageHandler? handler = null)
    {
        var refreshToken = ClinicRefreshStateStore.TryReadActiveRefreshToken(directory);
        if (string.IsNullOrWhiteSpace(refreshToken) || string.IsNullOrWhiteSpace(clinicApiUrl))
        {
            return false;
        }

        if (!Uri.TryCreate(clinicApiUrl.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri))
        {
            return false;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        using var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        try
        {
            using var response = await client.PostAsJsonAsync(
                new Uri(baseUri, "api/auth/logout"),
                new LogoutBody { RefreshToken = refreshToken },
                JsonOptions,
                timeout.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            return false;
        }
    }

    private sealed class LogoutBody
    {
        [JsonPropertyName("refresh_token")]
        public required string RefreshToken { get; init; }
    }
}
