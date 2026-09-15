using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Clinic.Api.Security;

namespace Clinic.Tests.Infrastructure;

public static class CorePushHttp
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly ConcurrentDictionary<Guid, (Guid DeviceId, Guid RegistrationKey, Guid DeviceApiKey)> CoreCredentials = new();
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> CoreCredentialLocks = new();

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPushAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreApiKey = true,
        Guid? apiKey = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/push",
            json,
            cancellationToken,
            attachCoreApiKey: attachCoreApiKey,
            apiKey: apiKey);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPullAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreApiKey = true,
        Guid? apiKey = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/pull",
            json,
            cancellationToken,
            attachCoreApiKey: attachCoreApiKey,
            apiKey: apiKey);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostAckAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreApiKey = true,
        Guid? apiKey = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/ack",
            json,
            cancellationToken,
            attachCoreApiKey: attachCoreApiKey,
            apiKey: apiKey);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPairAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(
            client,
            "/api/auth/pair",
            json,
            cancellationToken,
            attachMobileAuth: false,
            attachCoreApiKey: false);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostMobilePullAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachAuth = true)
    {
        return await PostAsync(client, "/api/sync/mobile/pull", json, cancellationToken, attachAuth);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostMobilePushAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachAuth = true)
    {
        return await PostAsync(client, "/api/sync/mobile/push", json, cancellationToken, attachAuth);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostJsonAsync(
        HttpClient client,
        string url,
        string json,
        string? bearerToken = null,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(
            client,
            url,
            json,
            cancellationToken,
            attachMobileAuth: false,
            bearerToken: bearerToken,
            attachCoreApiKey: false);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> GetJsonAsync(
        HttpClient client,
        string url,
        string? bearerToken = null,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrWhiteSpace(bearerToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        string raw = await response.Content.ReadAsStringAsync(cancellationToken);
        JsonDocument body = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        return (response, body);
    }

    private static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostAsync(
        HttpClient client,
        string url,
        string json,
        CancellationToken cancellationToken = default,
        bool attachMobileAuth = true,
        string? bearerToken = null,
        bool attachCoreApiKey = true,
        Guid? apiKey = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrWhiteSpace(bearerToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        else if (attachMobileAuth && TryCreateMobileBearerToken(url, json, out string? token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (apiKey is { } explicitKey)
            request.Headers.TryAddWithoutValidation(CoreApiKeyAuthorizeAttribute.HeaderName, explicitKey.ToString());
        else if (attachCoreApiKey)
            await AttachCoreApiKeyAsync(client, request, url, json, cancellationToken);

        HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        string raw = await response.Content.ReadAsStringAsync(cancellationToken);
        JsonDocument body = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        return (response, body);
    }

    private static async Task AttachCoreApiKeyAsync(
        HttpClient client,
        HttpRequestMessage request,
        string url,
        string json,
        CancellationToken cancellationToken)
    {
        if (!url.Contains("/api/sync/core/", StringComparison.OrdinalIgnoreCase) ||
            !TryGetCustomerId(json, out Guid customerId))
        {
            return;
        }

        SemaphoreSlim gate = CoreCredentialLocks.GetOrAdd(customerId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            (Guid deviceId, Guid registrationKey, Guid deviceApiKey) = CoreCredentials.GetOrAdd(
                customerId,
                _ => (Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));

            if (deviceApiKey == Guid.Empty)
            {
                var (_, pairBody) = await PostPairAsync(
                    client,
                    PairRequest(deviceId, registrationKey, customerId, deviceName: "test-device", platform: "test", version: "1.0.0"),
                    cancellationToken);

                if (!pairBody.RootElement.TryGetProperty("data", out JsonElement data) ||
                    !data.TryGetProperty("device_api_key", out JsonElement deviceApiKeyElement) ||
                    !Guid.TryParse(deviceApiKeyElement.GetString(), out deviceApiKey))
                {
                    throw new InvalidOperationException(
                        $"Core test pairing failed for customer '{customerId}': {pairBody.RootElement}");
                }

                CoreCredentials[customerId] = (deviceId, registrationKey, deviceApiKey);
            }

            request.Headers.TryAddWithoutValidation(
                CoreApiKeyAuthorizeAttribute.HeaderName,
                deviceApiKey.ToString());
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool TryGetCustomerId(string json, out Guid customerId)
    {
        customerId = default;
        try
        {
            using JsonDocument document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            if (!document.RootElement.TryGetProperty("customer_id", out JsonElement customerIdElement))
                return false;

            return Guid.TryParse(customerIdElement.GetString(), out customerId) && customerId != Guid.Empty;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryCreateMobileBearerToken(string url, string json, out string? token)
    {
        token = null;
        if (!url.Contains("/api/sync/mobile/", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            JsonElement root = document.RootElement;

            string? customerId = root.TryGetProperty("customer_id", out JsonElement customerIdElement)
                ? customerIdElement.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(customerId))
                return false;

            token = TestJwt.Create(customerId);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string PushRequest(Guid customerId, Guid batchId, string changesJson) =>
        $$"""
        {
          "customer_id": "{{customerId}}",
          "batch_id": "{{batchId}}",
          "changes": {{changesJson}}
        }
        """;

    public static string PairRequest(
        Guid deviceId,
        Guid apiKey,
        Guid? customerId,
        string deviceName = "Clinic Tablet",
        string platform = "android",
        string version = "1.0.0",
        string productId = "dentrooper360")
    {
        string customerJson = customerId is { } id
            ? $"\"{id}\""
            : "null";

        return $$"""
            {
              "customer_id": {{customerJson}},
              "product_id": "{{productId}}",
              "device_id": "{{deviceId}}",
              "device_name": "{{deviceName}}",
              "platform": "{{platform}}",
              "version": "{{version}}",
              "x_api_key": "{{apiKey}}"
            }
            """;
    }

    public static JsonElement Data(JsonDocument body) => body.RootElement.GetProperty("data");

    public static JsonElement Errors(JsonDocument body) =>
        body.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array
            ? errors
            : Data(body).GetProperty("errors");

    public static IReadOnlyList<string> ErrorCodes(JsonDocument body)
    {
        if (!body.RootElement.TryGetProperty("errors", out var topErrors) || topErrors.ValueKind != JsonValueKind.Array)
            topErrors = default;

        List<string> codes = [];

        if (topErrors.ValueKind == JsonValueKind.Array)
            codes.AddRange(ReadCodes(topErrors));

        if (body.RootElement.TryGetProperty("data", out var data) &&
            data.ValueKind == JsonValueKind.Object &&
            data.TryGetProperty("errors", out var dataErrors) &&
            dataErrors.ValueKind == JsonValueKind.Array)
        {
            codes.AddRange(ReadCodes(dataErrors));
        }

        return codes;
    }

    public static IReadOnlyList<string> WarningCodes(JsonDocument body)
    {
        if (!body.RootElement.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("warnings", out var warnings) ||
            warnings.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return ReadCodes(warnings);
    }

    private static List<string> ReadCodes(JsonElement array)
    {
        return [.. array.EnumerateArray()
            .Select(item => item.GetProperty("code").GetString() ?? string.Empty)];
    }
}
