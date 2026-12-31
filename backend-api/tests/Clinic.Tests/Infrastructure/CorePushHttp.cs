using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public static class CorePushHttp
{
    public static readonly Guid MobileTestDeviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static readonly ConditionalWeakTable<HttpClient, IServiceProvider> ClientServices = new();

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static void AttachFactory(HttpClient client, CorePushWebApplicationFactory factory) =>
        AttachServices(client, factory.Services);

    public static void AttachServices(HttpClient client, IServiceProvider services)
    {
        ClientServices.Remove(client);
        ClientServices.Add(client, services);
    }

    public static string IssuePairedDeviceToken(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        Guid? deviceId = null) =>
        IssuePairedDeviceToken(factory.Services, customerId, deviceId);

    public static string IssuePairedDeviceToken(
        IServiceProvider services,
        Guid customerId,
        Guid? deviceId = null)
    {
        DeviceSessionTokens session = AuthTestSeed.IssueDeviceSessionAsync(
            services,
            customerId,
            deviceId ?? MobileTestDeviceId)
            .GetAwaiter()
            .GetResult();
        return session.AccessToken;
    }

    public static (string AccessToken, string ProviderSessionToken) IssueMobileSyncCredentials(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        Guid? deviceId = null) =>
        IssueMobileSyncCredentials(factory.Services, customerId, deviceId);

    public static (string AccessToken, string ProviderSessionToken) IssueMobileSyncCredentials(
        IServiceProvider services,
        Guid customerId,
        Guid? deviceId = null)
    {
        Guid resolvedDeviceId = deviceId ?? MobileTestDeviceId;
        AuthTestUser user = AuthTestSeed.EnsureProvider(services, customerId);
        DeviceSessionTokens deviceSession = AuthTestSeed.IssueDeviceSessionAsync(
            services,
            customerId,
            resolvedDeviceId)
            .GetAwaiter()
            .GetResult();

        using IServiceScope scope = services.CreateScope();
        Clinic.Application.Security.Sessions.IOperatorSessionService providerSessions =
            scope.ServiceProvider.GetRequiredService<Clinic.Application.Security.Sessions.IOperatorSessionService>();

        Clinic.Application.Security.Sessions.IssuedOperatorSession providerSession = providerSessions.IssueAsync(
            user.ProviderId,
            customerId,
            deviceSession.RegistrationId,
            resolvedDeviceId,
            deviceSession.SessionId,
            user.OperatorId,
            CancellationToken.None)
            .GetAwaiter()
            .GetResult()
            ?? throw new InvalidOperationException("Provider session issuance was refused.");

        return (deviceSession.AccessToken, providerSession.RawToken);
    }

    public static string IssueCoreToken(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        string productId = "dentrooper360",
        string? installationId = null) =>
        IssueCoreToken(factory.Services, customerId, productId, installationId);

    public static string IssueCoreToken(
        IServiceProvider services,
        Guid customerId,
        string productId = "dentrooper360",
        string? installationId = null)
    {
        CoreSessionTokens session = AuthTestSeed.IssueCoreSessionAsync(
            services,
            customerId,
            productId,
            installationId)
            .GetAwaiter()
            .GetResult();
        return session.AccessToken;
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

    public static Dictionary<string, string> PullOperationIds(JsonDocument pullBody, string table)
    {
        Dictionary<string, string> ids = new(StringComparer.OrdinalIgnoreCase);
        JsonElement changes = Data(pullBody).GetProperty("changes").GetProperty(table);
        foreach (string bucket in new[] { "created", "updated", "deleted" })
        {
            if (!changes.TryGetProperty(bucket, out JsonElement rows) || rows.ValueKind != JsonValueKind.Array)
                continue;

            foreach (JsonElement row in rows.EnumerateArray())
            {
                string mobileId = row.GetProperty("mobile_id").GetString()!;
                string operationId = row.GetProperty("operation_id").GetString()!;
                ids[mobileId] = operationId;
            }
        }

        return ids;
    }

    public static string PullOperationId(JsonDocument pullBody, string table, string mobileId)
    {
        JsonElement changes = Data(pullBody).GetProperty("changes").GetProperty(table);
        foreach (string bucket in new[] { "created", "updated", "deleted" })
        {
            if (!changes.TryGetProperty(bucket, out JsonElement rows) || rows.ValueKind != JsonValueKind.Array)
                continue;

            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (string.Equals(row.GetProperty("mobile_id").GetString(), mobileId, StringComparison.OrdinalIgnoreCase))
                    return row.GetProperty("operation_id").GetString()
                        ?? throw new InvalidOperationException($"Pull row {table} {mobileId} is missing operation_id.");
            }
        }

        throw new InvalidOperationException($"Pull response did not contain {table} {mobileId}.");
    }

    public static string CreatedAckItems(JsonDocument pullBody, string table, Func<string, int, string> coreIdFor)
    {
        JsonElement created = Data(pullBody).GetProperty("changes").GetProperty(table).GetProperty("created");
        var items = new List<string>();
        int index = 0;
        foreach (JsonElement row in created.EnumerateArray())
        {
            string mobileId = row.GetProperty("mobile_id").GetString()!;
            string operationId = row.GetProperty("operation_id").GetString()!;
            items.Add($$"""{"operation_id":"{{operationId}}","table":"{{table}}","mobile_id":"{{mobileId}}","core_id":"{{coreIdFor(mobileId, index)}}"}""");
            index++;
        }

        return string.Join(',', items);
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
        CancellationToken cancellationToken = default,
        string? providerSessionToken = null)
    {
        return await PostAsync(
            client,
            url,
            json,
            cancellationToken,
            attachMobileAuth: false,
            bearerToken: bearerToken,
            attachCoreAuth: false,
            providerSessionToken: providerSessionToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> GetJsonAsync(
        HttpClient client,
        string url,
        string? bearerToken = null,
        string? apiKey = null,
        CancellationToken cancellationToken = default,
        string? providerSessionToken = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrWhiteSpace(bearerToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        if (!string.IsNullOrWhiteSpace(providerSessionToken))
            request.Headers.TryAddWithoutValidation(AuthHeaders.ProviderSession, providerSessionToken);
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
        bool attachCoreAuth = true,
        string? providerSessionToken = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        string? effectiveProviderSessionToken = providerSessionToken;

        if (!string.IsNullOrWhiteSpace(bearerToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        else if (attachMobileAuth && TryCreateMobileCredentials(client, url, json, out string? token, out string? autoProviderToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            effectiveProviderSessionToken ??= autoProviderToken;
        }
        else if (attachCoreAuth && TryCreateCoreBearerToken(client, url, json, out string? coreToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", coreToken);

        if (!string.IsNullOrWhiteSpace(effectiveProviderSessionToken))
            request.Headers.TryAddWithoutValidation(AuthHeaders.ProviderSession, effectiveProviderSessionToken);

        HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        string raw = await response.Content.ReadAsStringAsync(cancellationToken);
        JsonDocument body = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        return (response, body);
    }

    private static bool TryCreateCoreBearerToken(HttpClient client, string url, string json, out string? token)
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

            if (!ClientServices.TryGetValue(client, out IServiceProvider? services))
            {
                throw new InvalidOperationException(
                    "Core sync test client has no attached services. Call CreateClientAndEnsureDatabase or AttachServices.");
            }

            token = IssueCoreToken(services, parsed);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryCreateMobileCredentials(
        HttpClient client,
        string url,
        string json,
        out string? token,
        out string? providerSessionToken)
    {
        token = null;
        providerSessionToken = null;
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

            if (!ClientServices.TryGetValue(client, out IServiceProvider? services))
            {
                throw new InvalidOperationException(
                    "Mobile sync test client has no attached services. Call CreateClientAndEnsureDatabase before pull or push.");
            }

            (token, providerSessionToken) = IssueMobileSyncCredentials(
                services,
                parsedCustomerId,
                MobileTestDeviceId);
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
