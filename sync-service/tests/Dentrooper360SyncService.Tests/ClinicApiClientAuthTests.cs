using System.Net;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Data;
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
    public async Task VerifyCustomer_sends_get_with_api_key_query_and_installation_id()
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

        var (client, _) = CreateClient(handler, apiKey: "crm-secret");

        var result = await client.VerifyCustomerAsync(
            CustomerId,
            "dentrooper360",
            "0f8fad5b-d9cb-469f-a165-70867728950e",
            apiKey: null,
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("access-1", result.Data!.AccessToken);
        Assert.Equal("refresh-1", result.Data.RefreshToken);
        Assert.Equal("dentrooper360", result.Data.ProductId);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("/api/auth/verify-customer", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.Equal(
            "?customerId=3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73&productId=dentrooper360&installationId=0f8fad5b-d9cb-469f-a165-70867728950e",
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

        var (client, _) = CreateClient(handler, apiKey: "crm-secret");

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
    public async Task Failed_response_exposes_error_codes_and_server_date()
    {
        var serverDate = DateTimeOffset.Parse("2026-11-03T12:00:00Z");
        var handler = new RecordingHandler(_ =>
        {
            var response = JsonResponse(
                HttpStatusCode.Unauthorized,
                """
                {
                  "success": false,
                  "errors": [ { "code": "REFRESH_TOKEN_REUSE_DETECTED", "message": "Refresh token reuse detected." } ]
                }
                """);
            response.Headers.Date = serverDate;
            return response;
        });
        var (client, _) = CreateClient(handler, apiKey: "crm-secret");

        var result = await client.RefreshAsync("refresh-1", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal(["REFRESH_TOKEN_REUSE_DETECTED"], result.ErrorCodes);
        Assert.Equal(serverDate, result.ServerDate);
    }

    [Fact]
    public async Task Revoke_posts_refresh_token_to_logout()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        var (client, _) = CreateClient(handler, apiKey: "crm-secret");

        Assert.True(await client.RevokeAsync("refresh-1", CancellationToken.None));

        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("/api/auth/logout", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.False(handler.LastRequest.Headers.Contains(ClinicApiClient.ApiKeyHeaderName));
        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        Assert.Equal("refresh-1", document.RootElement.GetProperty("refresh_token").GetString());
    }

    [Fact]
    public async Task Revoke_returns_false_on_network_failure()
    {
        var handler = new RecordingHandler(_ => throw new HttpRequestException("offline"));
        var (client, _) = CreateClient(handler, apiKey: "crm-secret");

        Assert.False(await client.RevokeAsync("refresh-1", CancellationToken.None));
    }

    [Fact]
    public async Task Pull_sends_bearer_token_without_api_key()
    {
        var auth = new FakeAuthSession { AccessToken = "bearer-token" };
        var handler = new RecordingHandler(_ => JsonResponse(HttpStatusCode.OK, EmptyPullSuccessJson));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(1, auth.GetAccessTokenCount);
        Assert.Empty(auth.Renewals);
        Assert.False(handler.LastRequest!.Headers.Contains(ClinicApiClient.ApiKeyHeaderName));
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization!.Scheme);
        Assert.Equal("bearer-token", handler.LastRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task Pull_on_401_passes_rejected_token_and_codes_then_retries_once()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1", RenewedToken = "token-2" };
        var handler = new RecordingHandler(request =>
            request.Headers.Authorization?.Parameter == "token-1"
                ? ErrorResponse(HttpStatusCode.Unauthorized, CoreAuthErrorCodes.AccessTokenExpired)
                : JsonResponse(HttpStatusCode.OK, EmptyPullSuccessJson));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(2, handler.RequestCount);
        var renewal = Assert.Single(auth.Renewals);
        Assert.Equal("token-1", renewal.RejectedToken);
        Assert.Equal([CoreAuthErrorCodes.AccessTokenExpired], renewal.ErrorCodes);
        Assert.Equal("token-2", handler.AuthorizationParameters[^1]);
    }

    [Fact]
    public async Task Pull_on_repeated_401_does_not_loop()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1", RenewedToken = "token-2" };
        var handler = new RecordingHandler(_ => ErrorResponse(HttpStatusCode.Unauthorized, CoreAuthErrorCodes.InvalidAccessToken));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal(2, handler.RequestCount);
        Assert.Single(auth.Renewals);
    }

    [Fact]
    public async Task Pull_on_401_returns_failure_when_renewal_fails()
    {
        var auth = new FakeAuthSession
        {
            AccessToken = "token-1",
            RenewResult = CoreAuthTokenResult.Failure("Clinic authentication is blocked (SESSION_REVOKED)."),
        };
        var handler = new RecordingHandler(_ => ErrorResponse(HttpStatusCode.Unauthorized, CoreAuthErrorCodes.SessionRevoked));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal("Clinic authentication is blocked (SESSION_REVOKED).", result.ErrorMessage);
        Assert.Equal(1, handler.RequestCount);
        Assert.Single(auth.Renewals);
    }

    [Fact]
    public async Task Pull_on_403_is_not_renewed()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1", RenewedToken = "token-2" };
        var handler = new RecordingHandler(_ => ErrorResponse(HttpStatusCode.Forbidden, "CUSTOMER_MISMATCH"));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
        Assert.Equal(["CUSTOMER_MISMATCH"], result.ErrorCodes);
        Assert.Equal(1, handler.RequestCount);
        Assert.Empty(auth.Renewals);
    }

    [Fact]
    public async Task Pull_returns_failure_when_access_token_unavailable()
    {
        var auth = new FakeAuthSession
        {
            GetAccessTokenResult = CoreAuthTokenResult.Failure("session missing"),
        };
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not be called."));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = CustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(0, result.StatusCode);
        Assert.Equal("session missing", result.ErrorMessage);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task Pull_without_request_customer_is_not_sent()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1" };
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not be called."));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

        var result = await client.PullAsync(new CorePullRequest(), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task Push_sends_bearer_token_and_snake_case_body()
    {
        var auth = new FakeAuthSession { AccessToken = "bearer-token" };
        var handler = new RecordingHandler(_ => JsonResponse(HttpStatusCode.OK, EmptyPushSuccessJson));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);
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
    public async Task Push_on_401_renews_and_retries_once()
    {
        var auth = new FakeAuthSession { AccessToken = "token-1", RenewedToken = "token-2" };
        var handler = new RecordingHandler(request =>
            request.Headers.Authorization?.Parameter == "token-1"
                ? ErrorResponse(HttpStatusCode.Unauthorized, CoreAuthErrorCodes.AccessTokenExpired)
                : JsonResponse(HttpStatusCode.OK, EmptyPushSuccessJson));
        var (client, runtime) = CreateClient(handler, apiKey: "crm-secret");
        using var scope = BeginTenant(runtime, auth);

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
        Assert.Single(auth.Renewals);
        Assert.Equal("token-2", handler.AuthorizationParameters[^1]);
    }

    private static (ClinicApiClient Client, TenantRuntimeAccessor Runtime) CreateClient(
        RecordingHandler handler,
        string apiKey)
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

        var runtime = new TenantRuntimeAccessor();
        return (new ClinicApiClient(new StubHttpClientFactory(handler), settings, runtime), runtime);
    }

    private static IDisposable BeginTenant(TenantRuntimeAccessor runtime, ICoreAuthSessionService session) =>
        runtime.Begin(new TenantRuntime(
            new TenantRegistration(CustomerId.ToString("D"), "prod", Enabled: true, @"C:\tenants\a", "sql", "db", "login"),
            new TenantClinicSettings("https://clinic.example/", "crm-secret", CustomerId),
            CoreDatabase.FromConnectionString(
                "Server=localhost;Database=stub;User ID=stub;Password=stub;Encrypt=True;TrustServerCertificate=True"),
            session));

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private static HttpResponseMessage ErrorResponse(HttpStatusCode statusCode, string code) =>
        JsonResponse(statusCode, $$"""{"success":false,"errors":[{"code":"{{code}}","message":"rejected"}]}""");

    private sealed class FakeAuthSession : ICoreAuthSessionService
    {
        public string AccessToken { get; set; } = "access-token";

        public string? RenewedToken { get; init; }

        public CoreAuthTokenResult? GetAccessTokenResult { get; init; }

        public CoreAuthTokenResult? RenewResult { get; init; }

        public int GetAccessTokenCount { get; private set; }

        public List<(string RejectedToken, IReadOnlyList<string> ErrorCodes)> Renewals { get; } = [];

        public bool HasSession => true;

        public Task<CoreAuthSessionResult> EstablishAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken) =>
            Task.FromResult(CoreAuthSessionResult.Success());

        public Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken)
        {
            GetAccessTokenCount++;
            return Task.FromResult(GetAccessTokenResult ?? CoreAuthTokenResult.Success(AccessToken, CustomerId));
        }

        public Task<CoreAuthTokenResult> RenewAfterRejectionAsync(
            string rejectedAccessToken,
            IReadOnlyList<string> errorCodes,
            CancellationToken cancellationToken)
        {
            Renewals.Add((rejectedAccessToken, errorCodes));
            if (RenewResult is not null)
            {
                return Task.FromResult(RenewResult);
            }

            AccessToken = RenewedToken ?? AccessToken;
            return Task.FromResult(CoreAuthTokenResult.Success(AccessToken, CustomerId));
        }

        public void Invalidate()
        {
        }

        public string? InvalidateAndTakeRefreshToken() => null;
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
