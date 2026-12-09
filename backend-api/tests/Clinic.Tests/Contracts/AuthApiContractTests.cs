using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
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
    public async Task Login_ValidCredentials_ReturnsProviderProfile()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        JsonElement profile = CorePushHttp.Data(body);
        Assert.False(profile.TryGetProperty("access_token", out _));
        Assert.False(profile.TryGetProperty("refresh_token", out _));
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
    }

    [Fact]
    public async Task Login_WithoutDeviceSession_Returns401()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(user.CustomerId, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_CoreToken_Returns401()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(user.CustomerId, pairing.DeviceId),
            bearerToken: TestJwt.CreateCore(user.CustomerId.ToString("D")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceSessionRequired, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Login_MismatchedCustomer_Returns403()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(Guid.NewGuid(), pairing.DeviceId),
            bearerToken: TestJwt.CreateDevice(user.CustomerId, pairing.DeviceId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceSessionMismatch, CorePushHttp.ErrorCodes(body));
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
        string originalRefresh = await AuthTestSeed.IssueProviderRefreshTokenAsync(_factory, user.CustomerId);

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
    public async Task Login_CoreSha256StoredPassword_ReturnsProvider()
    {
        AuthTestUser user = AuthTestSeed.SeedProviderWithRawSha256Password(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(user.ProviderId, CorePushHttp.Data(body).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndRejectsOldToken()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        string originalRefresh = await AuthTestSeed.IssueProviderRefreshTokenAsync(_factory, user.CustomerId);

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
        string refreshToken = await AuthTestSeed.IssueProviderRefreshTokenAsync(_factory, user.CustomerId);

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
    public async Task Refresh_DeviceSession_RotatesTokenWhileDeviceStaysPaired()
    {
        Guid customerId = Guid.NewGuid();
        Guid deviceId = Guid.NewGuid();
        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));

        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);
        string originalRefresh = CorePushHttp.Data(pairBody).GetProperty("refresh_token").GetString()!;

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}", "device_id": "{{deviceId}}" }""");

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        JsonElement data = CorePushHttp.Data(refreshBody);
        string rotatedRefresh = data.GetProperty("refresh_token").GetString()!;
        Assert.NotEqual(originalRefresh, rotatedRefresh);
        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(data.GetProperty("access_token").GetString());
        Assert.Equal(AuthTokenKinds.Device, jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.TokenKind).Value);
        Assert.Equal(customerId.ToString("D"), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal(deviceId.ToString("D"), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.DeviceId).Value);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            DevicePairing pairing = db.DevicePairings.Single(item => item.DeviceId == deviceId);
            db.DevicePairings.Remove(pairing);
            db.SaveChanges();
        }

        var (deniedResponse, deniedBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefresh}}" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, deniedResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceNotPaired, CorePushHttp.ErrorCodes(deniedBody));
    }

    [Fact]
    public async Task Logout_RevokesDeviceRefreshToken()
    {
        Guid customerId = Guid.NewGuid();
        Guid deviceId = Guid.NewGuid();
        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);
        string refreshToken = CorePushHttp.Data(pairBody).GetProperty("refresh_token").GetString()!;

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(refreshBody));
    }

    [Fact]
    public async Task Refresh_DeviceSession_ReuseOfRotatedTokenRevokesReplacement()
    {
        Guid customerId = Guid.NewGuid();
        Guid deviceId = Guid.NewGuid();
        var (_, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));
        string originalRefresh = CorePushHttp.Data(pairBody).GetProperty("refresh_token").GetString()!;

        var (_, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}", "device_id": "{{deviceId}}" }""");
        string rotatedRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;

        var (reuseResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);

        var (successorResponse, successorBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefresh}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, successorResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(successorBody));
    }

    [Fact]
    public async Task Me_ReturnsProfileWithValidJwt()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        string accessToken = await AuthTestSeed.IssueProviderAccessTokenAsync(_factory, user.CustomerId);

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
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, customerId);
        return CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(customerId, pairing.DeviceId, username, password),
            bearerToken: TestJwt.CreateDevice(customerId, pairing.DeviceId));
    }

    private static string LoginJson(
        Guid customerId,
        Guid deviceId,
        string username = AuthTestSeed.Username,
        string password = AuthTestSeed.Password) =>
        $$"""
        {
          "customer_id": "{{customerId}}",
          "username": "{{username}}",
          "password": "{{password}}",
          "device_id": "{{deviceId}}"
        }
        """;
}
