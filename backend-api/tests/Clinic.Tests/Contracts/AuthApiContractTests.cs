using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class AuthApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthApiContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokensAndUser()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        JsonElement data = CorePushHttp.Data(body);
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("access_token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("refresh_token").GetString()));
        Assert.True(data.GetProperty("expires_at").GetDateTimeOffset() > DateTimeOffset.UtcNow);

        JsonElement profile = data.GetProperty("user");
        Assert.Equal(user.ProviderId, profile.GetProperty("id").GetString());
        Assert.Equal(user.CustomerId.ToString(), profile.GetProperty("customer_id").GetString());
        Assert.Equal("Ada Lovelace", profile.GetProperty("full_name").GetString());
        Assert.Equal("ada@example.com", profile.GetProperty("email").GetString());
        Assert.Equal(42, profile.GetProperty("color").GetInt32());
        Assert.Equal("full_clinic", profile.GetProperty("sync_scope").GetString());
        Assert.Equal("RECEPTION", profile.GetProperty("role_name").GetString());
        Assert.Equal(1, profile.GetProperty("scope_version").GetInt32());
        Assert.False(profile.TryGetProperty("starting_hour", out _));
        Assert.False(profile.TryGetProperty("ending_hour", out _));
        Assert.False(profile.TryGetProperty("person", out _));

        string accessToken = data.GetProperty("access_token").GetString()!;
        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        Assert.Equal("RECEPTION", jwt.Claims.Single(c => c.Type == "role").Value);
        Assert.Equal("full_clinic", jwt.Claims.Single(c => c.Type == "sync_scope").Value);
        Assert.Equal("1", jwt.Claims.Single(c => c.Type == "scope_version").Value);
        Assert.Equal(user.CustomerId.ToString(), jwt.Claims.Single(c => c.Type == "customer_id").Value);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, "wrong");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Login_LockedAccount_Returns401()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(
            _factory,
            isLocked: true,
            lockedUntil: DateTimeOffset.UtcNow.AddMinutes(10));

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.AccountLocked, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Refresh_ReuseOfRotatedTokenRevokesFamily()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        var (_, loginBody) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        string originalRefresh = CorePushHttp.Data(loginBody).GetProperty("refresh_token").GetString()!;

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}" }""");

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        string rotatedRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;
        Assert.NotEqual(originalRefresh, rotatedRefresh);

        var (replayResponse, replayBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(replayBody));

        var (currentResponse, currentBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefresh}}" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, currentResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(currentBody));

        AuthAuditLog reuse = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.RefreshReuseDetected,
            succeeded: false);
        Assert.Equal(user.CustomerId, reuse.CustomerId);
        Assert.Equal(user.ProviderId, reuse.ProviderId);
    }

    [Fact]
    public async Task Login_CoreSha256StoredPassword_ReturnsTokens()
    {
        AuthTestUser user = AuthTestSeed.SeedProviderWithRawSha256Password(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(
            CorePushHttp.Data(body).GetProperty("access_token").GetString()));
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndRejectsOldToken()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        var (_, loginBody) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        string originalRefresh = CorePushHttp.Data(loginBody).GetProperty("refresh_token").GetString()!;

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}" }""");

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        string rotatedRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;
        Assert.NotEqual(originalRefresh, rotatedRefresh);

        var (replayResponse, replayBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(replayBody));
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        var (_, loginBody) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        string refreshToken = CorePushHttp.Data(loginBody).GetProperty("refresh_token").GetString()!;

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(refreshBody));
    }

    [Fact]
    public async Task Me_ReturnsProfileWithValidJwt()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        var (_, loginBody) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        string accessToken = CorePushHttp.Data(loginBody).GetProperty("access_token").GetString()!;

        var (response, body) = await CorePushHttp.GetJsonAsync(_client, "/api/auth/me", accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement profile = CorePushHttp.Data(body);
        Assert.Equal(user.ProviderId, profile.GetProperty("id").GetString());
        Assert.Equal(user.CustomerId.ToString(), profile.GetProperty("customer_id").GetString());
        Assert.Equal("Ada Lovelace", profile.GetProperty("full_name").GetString());
        Assert.Equal("ada@example.com", profile.GetProperty("email").GetString());
        Assert.Equal("full_clinic", profile.GetProperty("sync_scope").GetString());
        Assert.Equal("RECEPTION", profile.GetProperty("role_name").GetString());
        Assert.Equal(1, profile.GetProperty("scope_version").GetInt32());
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var (response, _) = await CorePushHttp.GetJsonAsync(_client, "/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private Task<(HttpResponseMessage Response, JsonDocument Body)> LoginAsync(
        Guid customerId,
        string username,
        string password)
    {
        return CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "username": "{{username}}",
              "password": "{{password}}"
            }
            """);
    }
}
