using System.Net;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Tenant;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class ClinicApiClientAuthTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");

    private const string EmptyPullSuccessJson =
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
        """;

    private const string EmptyPushSuccessJson =
        """
        {
          "success": true,
          "data": {
            "customerId": "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
            "batchId": "bbbbbbbb-cccc-dddd-eeee-ffffffffffff",
            "syncTimestamp": "2026-11-03T12:00:00+00:00",
            "createdCount": 0,
            "updatedCount": 0,
            "deletedCount": 0,
            "errors": [],
            "warnings": []
          }
        }
        """;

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
    public async Task Pull_sends_bearer_token_without_api_key()
    {
        var auth = new FakeAuthSession { AccessToken = "bearer-token" };
        var handler = new RecordingHandler(_ => JsonResponse(HttpStatusCode.OK, EmptyPullSuccessJson));
        var client = CreateClient(handler, apiKey: "crm-secret", auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(1, auth.GetAccessTokenCount);
        Assert.Equal(0, auth.ForceReauthenticateCount);
        Assert.False(handler.LastRequest!.Headers.Contains(ClinicApiClient.ApiKeyHeaderName));
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization!.Scheme);
        Assert.Equal("bearer-token", handler.LastRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task Pull_on_401_reauthenticates_and_retries_once()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1" };
        var handler = new RecordingHandler(request =>
        {
            var token = request.Headers.Authorization?.Parameter;
            if (token == "token-1")
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent(string.Empty),
                };
            }

            auth.AccessToken = "token-2";
            return JsonResponse(HttpStatusCode.OK, EmptyPullSuccessJson);
        });
        var client = CreateClient(handler, apiKey: "crm-secret", auth);

        // ForceReauthenticate updates the token the next GetAccessToken returns.
        auth.OnForceReauthenticate = () => auth.AccessToken = "token-2";

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(2, handler.RequestCount);
        Assert.Equal(2, auth.GetAccessTokenCount);
        Assert.Equal(1, auth.ForceReauthenticateCount);
        Assert.Equal("token-2", handler.AuthorizationParameters[^1]);
    }

    [Fact]
    public async Task Pull_on_401_returns_failure_when_reauthentication_fails()
    {
        var auth = new FakeAuthSession
        {
            AccessToken = "token-1",
            ForceReauthenticateResult = CoreAuthSessionResult.Failure("refresh failed"),
        };
        var handler = new RecordingHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent(string.Empty),
            });
        var client = CreateClient(handler, apiKey: "crm-secret", auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal("refresh failed", result.ErrorMessage);
        Assert.Equal(1, handler.RequestCount);
        Assert.Equal(1, auth.ForceReauthenticateCount);
    }

    [Fact]
    public async Task Pull_returns_failure_when_access_token_unavailable()
    {
        var auth = new FakeAuthSession
        {
            GetAccessTokenResult = CoreAuthTokenResult.Failure("session missing"),
        };
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not be called."));
        var client = CreateClient(handler, apiKey: "crm-secret", auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(0, result.StatusCode);
        Assert.Equal("session missing", result.ErrorMessage);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task Push_sends_bearer_token_and_snake_case_body()
    {
        var auth = new FakeAuthSession { AccessToken = "bearer-token" };
        var handler = new RecordingHandler(_ => JsonResponse(HttpStatusCode.OK, EmptyPushSuccessJson));
        var client = CreateClient(handler, apiKey: "crm-secret", auth);
        var batchId = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");

        var result = await client.PushAsync(
            new CorePushRequest
            {
                CustomerId = CustomerId.ToString(),
                BatchId = batchId.ToString(),
                Changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase)
                {
                    ["blood_types"] = new SyncTableChanges(),
                },
            },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(batchId, result.Data!.BatchId);
        Assert.Equal("/api/sync/core/push", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.False(handler.LastRequest.Headers.Contains(ClinicApiClient.ApiKeyHeaderName));
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization!.Scheme);
        Assert.Equal("bearer-token", handler.LastRequest.Headers.Authorization.Parameter);

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        Assert.Equal(CustomerId.ToString(), document.RootElement.GetProperty("customer_id").GetString());
        Assert.Equal(batchId.ToString(), document.RootElement.GetProperty("batch_id").GetString());
        Assert.True(document.RootElement.GetProperty("changes").TryGetProperty("blood_types", out _));
    }

    [Fact]
    public async Task Push_on_401_reauthenticates_and_retries_once()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1" };
        var handler = new RecordingHandler(request =>
        {
            var token = request.Headers.Authorization?.Parameter;
            if (token == "token-1")
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent(string.Empty),
                };
            }

            return JsonResponse(HttpStatusCode.OK, EmptyPushSuccessJson);
        });
        var client = CreateClient(handler, apiKey: "crm-secret", auth);
        auth.OnForceReauthenticate = () => auth.AccessToken = "token-2";

        var result = await client.PushAsync(
            new CorePushRequest
            {
                CustomerId = CustomerId.ToString(),
                BatchId = Guid.NewGuid().ToString(),
                Changes = new Dictionary<string, SyncTableChanges>(StringComparer.OrdinalIgnoreCase),
            },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(2, handler.RequestCount);
        Assert.Equal(1, auth.ForceReauthenticateCount);
        Assert.Equal("token-2", handler.AuthorizationParameters[^1]);
    }

    private static ClinicApiClient CreateClient(
        RecordingHandler handler,
        string apiKey,
        ICoreAuthSessionService? authSession = null)
    {
        var emptyConfigDirectory = Path.Combine(Path.GetTempPath(), "Dentrooper360SyncService.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(emptyConfigDirectory);

        var settings = new ClinicSettings(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Clinic:BaseUrl"] = "https://clinic.example/",
                    ["Clinic:ApiKey"] = apiKey,
                })
                .Build(),
            emptyConfigDirectory);

        var factory = new StubHttpClientFactory(handler);
        var session = authSession ?? new FakeAuthSession();
        return new ClinicApiClient(
            factory,
            settings,
            new Lazy<ICoreAuthSessionService>(() => session),
            new TenantRuntimeAccessor());
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private sealed class FakeAuthSession : ICoreAuthSessionService
    {
        public string AccessToken { get; set; } = "access-token";

        public CoreAuthTokenResult? GetAccessTokenResult { get; set; }

        public CoreAuthSessionResult ForceReauthenticateResult { get; set; } = CoreAuthSessionResult.Success();

        public Action? OnForceReauthenticate { get; set; }

        public int GetAccessTokenCount { get; private set; }

        public int ForceReauthenticateCount { get; private set; }

        public bool HasSession => true;

        public Task<CoreAuthSessionResult> EstablishAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken) =>
            Task.FromResult(CoreAuthSessionResult.Success());

        public Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken)
        {
            GetAccessTokenCount++;
            return Task.FromResult(
                GetAccessTokenResult
                ?? CoreAuthTokenResult.Success(AccessToken));
        }

        public Task<CoreAuthSessionResult> ForceReauthenticateAsync(CancellationToken cancellationToken)
        {
            ForceReauthenticateCount++;
            OnForceReauthenticate?.Invoke();
            return Task.FromResult(ForceReauthenticateResult);
        }

        public void Invalidate()
        {
        }
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        public string? LastRequestBody { get; private set; }

        public int RequestCount { get; private set; }

        public List<string?> AuthorizationParameters { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            LastRequest = request;
            AuthorizationParameters.Add(request.Headers.Authorization?.Parameter);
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
