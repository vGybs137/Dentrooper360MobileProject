using System.Net;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public class ClinicApiClientAuthTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");

    [Fact]
    public async Task VerifyCustomer_sends_get_with_api_key_and_query()
    {
        var handler = new RecordingHandler(_ =>
            JsonResponse(
                HttpStatusCode.OK,
                """
                {
                  "success": true,
                  "data": {
                    "access_token": "access-1",
                    "refresh_token": "refresh-1",
                    "expires_at": "2026-11-03T16:00:00+00:00",
                    "customer_id": "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
                    "product_id": "dentrooper360"
                  }
                }
                """));

        var client = CreateClient(handler, apiKey: "crm-secret");

        var result = await client.VerifyCustomerAsync(CustomerId, "dentrooper360", CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("access-1", result.Data!.AccessToken);
        Assert.Equal("refresh-1", result.Data.RefreshToken);
        Assert.Equal("dentrooper360", result.Data.ProductId);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("/api/auth/verify-customer", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.Equal(
            "?customerId=3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73&productId=dentrooper360",
            handler.LastRequest.RequestUri.Query);
        Assert.True(handler.LastRequest.Headers.TryGetValues(ClinicApiClient.ApiKeyHeaderName, out var keys));
        Assert.Equal(["crm-secret"], keys);
        Assert.Null(handler.LastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task Refresh_posts_body_without_api_key_or_bearer()
    {
        var handler = new RecordingHandler(_ =>
            JsonResponse(
                HttpStatusCode.OK,
                """
                {
                  "success": true,
                  "data": {
                    "access_token": "access-2",
                    "refresh_token": "refresh-2",
                    "expires_at": "2026-11-03T20:00:00+00:00"
                  }
                }
                """));

        var client = CreateClient(handler, apiKey: "crm-secret");

        var result = await client.RefreshAsync("refresh-1", CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("access-2", result.Data!.AccessToken);
        Assert.Equal("refresh-2", result.Data.RefreshToken);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("/api/auth/refresh", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.False(handler.LastRequest.Headers.Contains(ClinicApiClient.ApiKeyHeaderName));
        Assert.Null(handler.LastRequest.Headers.Authorization);

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        Assert.Equal("refresh-1", document.RootElement.GetProperty("refresh_token").GetString());
        Assert.False(document.RootElement.TryGetProperty("device_id", out _));
    }

    [Fact]
    public async Task Pull_does_not_send_api_key_by_default()
    {
        var handler = new RecordingHandler(_ =>
            JsonResponse(
                HttpStatusCode.OK,
                """
                {
                  "success": true,
                  "data": {
                    "customerId": "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
                    "batchId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
                    "syncTimestamp": "2026-11-03T12:00:00+00:00",
                    "changes": {},
                    "createdCount": 0,
                    "updatedCount": 0,
                    "deletedCount": 0
                  }
                }
                """));

        var client = CreateClient(handler, apiKey: "crm-secret");

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(handler.LastRequest!.Headers.Contains(ClinicApiClient.ApiKeyHeaderName));
        Assert.Null(handler.LastRequest.Headers.Authorization);
    }

    private static ClinicApiClient CreateClient(RecordingHandler handler, string apiKey)
    {
        var settings = new ClinicSettings(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:BaseUrl"] = "https://clinic.example/",
                ["Clinic:ApiKey"] = apiKey,
            })
            .Build());

        var factory = new StubHttpClientFactory(handler);
        return new ClinicApiClient(factory, settings);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        public string? LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastRequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return responder(request);
        }
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false)
            {
                BaseAddress = new Uri("https://clinic.example/"),
            };
    }
}
