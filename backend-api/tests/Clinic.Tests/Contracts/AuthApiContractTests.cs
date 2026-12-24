using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Tokens;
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
    public async Task Login_ValidCredentials_ReturnsProviderProfileAndOpaqueProviderSession()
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

        string providerToken = profile.GetProperty("provider_session_token").GetString()!;
        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(providerToken));
        Assert.DoesNotContain('.', providerToken);
        Assert.True(response.Headers.TryGetValues(AuthHeaders.ProviderSession, out IEnumerable<string>? headerValues));
        Assert.Equal(providerToken, headerValues!.Single());

        DateTimeOffset expiresAt = profile.GetProperty("provider_session_expires_at").GetDateTimeOffset();
        DateTimeOffset absoluteExpiresAt = profile.GetProperty("provider_session_absolute_expires_at").GetDateTimeOffset();
        Assert.InRange(expiresAt, DateTimeOffset.UtcNow.AddDays(6.9), DateTimeOffset.UtcNow.AddDays(7.1));
        Assert.InRange(absoluteExpiresAt, DateTimeOffset.UtcNow.AddDays(29.9), DateTimeOffset.UtcNow.AddDays(30.1));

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

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(user.CustomerId, pairing.DeviceId),
            bearerToken: CorePushHttp.IssueCoreToken(_factory, user.CustomerId));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_LegacyProviderJwt_Returns401()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(user.CustomerId, pairing.DeviceId),
            bearerToken: TestJwt.CreateLegacyProviderJwt(user.CustomerId.ToString("D"), user.ProviderId));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_MismatchedCustomer_Returns403()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);
        DeviceSessionTokens deviceSession = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory,
            user.CustomerId,
            pairing.DeviceId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(Guid.NewGuid(), pairing.DeviceId),
            bearerToken: deviceSession.AccessToken);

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
    public async Task Login_CoreSha256StoredPassword_ReturnsProvider()
    {
        AuthTestUser user = AuthTestSeed.SeedProviderWithRawSha256Password(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(user.ProviderId, CorePushHttp.Data(body).GetProperty("id").GetString());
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
        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(rotatedRefresh));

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
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(deniedBody));
    }

    [Fact]
    public async Task Logout_RevokesDeviceSessionAndAccessJwtImmediately()
    {
        Guid customerId = Guid.NewGuid();
        Guid deviceId = Guid.NewGuid();
        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);

        string accessToken = CorePushHttp.Data(pairBody).GetProperty("access_token").GetString()!;
        string refreshToken = CorePushHttp.Data(pairBody).GetProperty("refresh_token").GetString()!;

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var (clinicsResponse, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: accessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, clinicsResponse.StatusCode);

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(refreshBody));
    }

    [Fact]
    public async Task Refresh_DeviceSession_ReuseOfRotatedTokenRevokesReplacementAndAuditsReuse()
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
        string rotatedAccess = CorePushHttp.Data(refreshBody).GetProperty("access_token").GetString()!;
        string rotatedRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;

        var (reuseResponse, reuseBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.RefreshTokenReuseDetected, CorePushHttp.ErrorCodes(reuseBody));

        AuthAuditLog reuse = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.RefreshReuseDetected,
            succeeded: false);
        Assert.Equal(customerId, reuse.CustomerId);
        Assert.Equal(deviceId.ToString("D"), reuse.DeviceId);

        var (successorResponse, successorBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefresh}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, successorResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(successorBody));

        var (clinicsAfterReuse, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: rotatedAccess);
        Assert.Equal(HttpStatusCode.Unauthorized, clinicsAfterReuse.StatusCode);
    }

    [Fact]
    public async Task Me_ReturnsProfileWithDeviceJwtAndProviderSessionHeader()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        var (deviceSession, providerSession) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory,
            user.CustomerId);

        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceSession.AccessToken,
            providerSessionToken: providerSession.RawToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement profile = CorePushHttp.Data(body);
        Assert.Equal(user.ProviderId, profile.GetProperty("id").GetString());
        Assert.Equal(user.CustomerId.ToString(), profile.GetProperty("customer_id").GetString());
        Assert.Equal("Ada Lovelace", profile.GetProperty("full_name").GetString());
        Assert.Equal("ada@example.com", profile.GetProperty("email").GetString());
        Assert.Equal("full_clinic", profile.GetProperty("sync_scope").GetString());
        Assert.Equal("RECEPTION", profile.GetProperty("role_name").GetString());
        Assert.Equal(1, profile.GetProperty("scope_version").GetInt32());
        Assert.Equal(providerSession.SessionId.ToString("D"), profile.GetProperty("provider_session_id").GetString());
        Assert.False(profile.TryGetProperty("provider_session_token", out _));
    }

    [Fact]
    public async Task Me_WithoutProviderSessionHeader_Returns401()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DeviceSessionTokens deviceSession = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory,
            user.CustomerId);

        var (response, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceSession.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var (response, _) = await CorePushHttp.GetJsonAsync(_client, "/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithProviderSessionHeaderOnly_RevokesProviderSessionWithoutRevokingDeviceSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        var (deviceSession, providerSession) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory,
            user.CustomerId);

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            "{}",
            providerSessionToken: providerSession.RawToken);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var (meResponse, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceSession.AccessToken,
            providerSessionToken: providerSession.RawToken);
        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);

        var (clinicsResponse, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: deviceSession.AccessToken);
        Assert.Equal(HttpStatusCode.OK, clinicsResponse.StatusCode);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> LoginAsync(
        Guid customerId,
        string username,
        string password)
    {
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, customerId);
        DeviceSessionTokens deviceSession = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory,
            customerId,
            pairing.DeviceId);

        return await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(customerId, pairing.DeviceId, username, password),
            bearerToken: deviceSession.AccessToken);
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
