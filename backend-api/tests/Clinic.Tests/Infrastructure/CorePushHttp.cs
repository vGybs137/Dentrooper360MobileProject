using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Clinic.Application.Security.Options;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public static class CorePushHttp
{
    public static readonly Guid MobileTestDeviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static readonly ConditionalWeakTable<HttpClient, CorePushWebApplicationFactory> Factories = new();

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static void AttachFactory(HttpClient client, CorePushWebApplicationFactory factory) =>
        Factories.Add(client, factory);

    public static string IssuePairedDeviceToken(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        Guid? deviceId = null)
    {
        Guid resolvedDeviceId = deviceId ?? MobileTestDeviceId;
        EnsureMobileDevicePaired(factory, customerId, resolvedDeviceId);
        return TestJwt.CreateDevice(customerId, resolvedDeviceId);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPushAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreAuth = true,
        string? bearerToken = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/push",
            json,
            cancellationToken,
            attachCoreAuth: attachCoreAuth,
            bearerToken: bearerToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostFirstSyncAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreAuth = true,
        string? bearerToken = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/first-sync",
            json,
            cancellationToken,
            attachCoreAuth: attachCoreAuth,
            bearerToken: bearerToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPullAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreAuth = true,
        string? bearerToken = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/pull",
            json,
            cancellationToken,
            attachCoreAuth: attachCoreAuth,
            bearerToken: bearerToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPersonPhotosAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreAuth = true,
        string? bearerToken = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/person-photos",
            json,
            cancellationToken,
            attachCoreAuth: attachCoreAuth,
            bearerToken: bearerToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostAckAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachCoreAuth = true,
        string? bearerToken = null)
    {
        return await PostAsync(
            client,
            "/api/sync/core/ack",
            json,
            cancellationToken,
            attachCoreAuth: attachCoreAuth,
            bearerToken: bearerToken);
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
            attachCoreAuth: false);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostMobilePatientPhotosAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default,
        bool attachAuth = true)
    {
        return await PostAsync(client, "/api/sync/mobile/patient-photos", json, cancellationToken, attachAuth);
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
            attachCoreAuth: false);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> GetJsonAsync(
        HttpClient client,
        string url,
        string? bearerToken = null,
        string? apiKey = null,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrWhiteSpace(bearerToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.TryAddWithoutValidation(CrmOptions.ApiKeyHeaderName, apiKey);
            request.Headers.TryAddWithoutValidation(CrmOptions.AlternateApiKeyHeaderName, apiKey);
        }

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
        bool attachCoreAuth = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrWhiteSpace(bearerToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        else if (attachMobileAuth && TryCreateMobileBearerToken(client, url, json, out string? token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        else if (attachCoreAuth && TryCreateCoreBearerToken(url, json, out string? coreToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", coreToken);

        HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        string raw = await response.Content.ReadAsStringAsync(cancellationToken);
        JsonDocument body = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        return (response, body);
    }

    private static bool TryCreateCoreBearerToken(string url, string json, out string? token)
    {
        token = null;
        if (!url.Contains("/api/sync/core/", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            if (!document.RootElement.TryGetProperty("customer_id", out JsonElement customerIdElement))
                return false;

            string? customerId = customerIdElement.GetString();
            if (string.IsNullOrWhiteSpace(customerId) || !Guid.TryParse(customerId, out Guid parsed) || parsed == Guid.Empty)
                return false;

            token = TestJwt.CreateCore(parsed.ToString("D"));
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryCreateMobileBearerToken(HttpClient client, string url, string json, out string? token)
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

            if (string.IsNullOrWhiteSpace(customerId) || !Guid.TryParse(customerId, out Guid parsedCustomerId))
                return false;

            if (!Factories.TryGetValue(client, out CorePushWebApplicationFactory? factory))
            {
                throw new InvalidOperationException(
                    "Mobile sync test client has no factory. Call CreateClientAndEnsureDatabase before pull or push.");
            }

            EnsureMobileDevicePaired(factory, parsedCustomerId, MobileTestDeviceId);
            token = TestJwt.CreateDevice(parsedCustomerId, MobileTestDeviceId);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void EnsureMobileDevicePaired(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        Guid deviceId)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DevicePairing? existing = db.DevicePairings
            .FirstOrDefault(item => item.DeviceId == deviceId && item.CustomerId == customerId);
        if (existing is not null)
        {
            if (existing.PairedAt is null)
            {
                existing.PairedAt = DateTimeOffset.UtcNow;
                db.SaveChanges();
            }

            return;
        }

        AuthTestSeed.SeedDevicePairing(factory, customerId, deviceId);
    }

    public static string PushRequest(Guid customerId, Guid batchId, string changesJson) =>
        $$"""
        {
          "customer_id": "{{customerId}}",
          "batch_id": "{{batchId}}",
          "changes": {{changesJson}}
        }
        """;

    public static string FirstSyncRequest(Guid customerId, Guid batchId, string changesJson) =>
        $$"""
        {
          "customer_id": "{{customerId}}",
          "batch_id": "{{batchId}}",
          "changes": {{changesJson}}
        }
        """;

    public static string PairRequest(
        Guid deviceId,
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
              "version": "{{version}}"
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
