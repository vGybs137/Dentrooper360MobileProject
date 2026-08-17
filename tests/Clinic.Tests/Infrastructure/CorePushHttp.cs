using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Infrastructure;

public static class CorePushHttp
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPushAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(client, "/api/sync/core/push", json, cancellationToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPullAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(client, "/api/sync/core/pull", json, cancellationToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostAckAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(client, "/api/sync/core/ack", json, cancellationToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostMobilePullAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(client, "/api/sync/mobile/pull", json, cancellationToken);
    }

    public static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostMobilePushAsync(
        HttpClient client,
        string json,
        CancellationToken cancellationToken = default)
    {
        return await PostAsync(client, "/api/sync/mobile/push", json, cancellationToken);
    }

    private static async Task<(HttpResponseMessage Response, JsonDocument Body)> PostAsync(
        HttpClient client,
        string url,
        string json,
        CancellationToken cancellationToken = default)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync(url, content, cancellationToken);
        string raw = await response.Content.ReadAsStringAsync(cancellationToken);
        JsonDocument body = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
        return (response, body);
    }

    public static string PushRequest(Guid customerId, Guid batchId, string changesJson) =>
        $$"""
        {
          "customer_id": "{{customerId}}",
          "batch_id": "{{batchId}}",
          "changes": {{changesJson}}
        }
        """;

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
