using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

/// <summary>
/// Regression tests for registration-wide revocation atomicity, provider session issuance versus
/// revocation, failed pairing isolation, and provider-only logout.
/// </summary>
public sealed class AuthCredentialIntegrityContractTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public AuthCredentialIntegrityContractTests()
    {
        _client = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task FailedPairingAttempts_NeverOverwriteValidRegistration_AndLockoutDoesNotRevokeDeviceCredentials()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        JsonElement pairData = await PairAsync(deviceId, user.CustomerId);
        string refreshToken = pairData.GetProperty("refresh_token").GetString()!;

        DevicePairing before = await LoadPairingAsync(deviceId, user.CustomerId);

        for (int i = 0; i < DevicePairingDefaults.MaxFailedAttempts; i++)
        {
            await CorePushHttp.PostPairAsync(
                _client,
                CorePushHttp.PairRequest(
                    deviceId,
                    customerId: null,
                    deviceName: "Attacker Device",
                    platform: "ios",
                    version: "9.9.9",
                    productId: "attacker-product"));
        }

        DevicePairing after = await LoadPairingAsync(deviceId, user.CustomerId);
        Assert.Equal(before.Id, after.Id);
        Assert.Equal(before.ProductId, after.ProductId);
        Assert.Equal(before.DeviceName, after.DeviceName);
        Assert.Equal(before.Platform, after.Platform);
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.ApiKeyHash, after.ApiKeyHash);
        Assert.Equal(before.PairedAt, after.PairedAt);
        Assert.True(after.IsLocked);

        var (lockedRefresh, lockedBody) = await RefreshAsync(refreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, lockedRefresh.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceLocked, CorePushHttp.ErrorCodes(lockedBody));

        _factory.Clock.Advance(DevicePairingDefaults.LockoutDuration + TimeSpan.FromMinutes(1));

        var (unlockedRefresh, unlockedBody) = await RefreshAsync(refreshToken);
        Assert.Equal(HttpStatusCode.OK, unlockedRefresh.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(
            CorePushHttp.Data(unlockedBody).GetProperty("access_token").GetString()));
    }

    [Fact]
    public async Task ProviderLogout_RevokesOnlyThatProviderSession_AndPreservesDeviceCredentials()
    {
        Guid customerId = Guid.NewGuid();
        AuthTestSeed.SeedProvider(_factory.Services, customerId: customerId, username: "doc-alpha");
        AuthTestSeed.SeedProvider(_factory.Services, customerId: customerId, username: "doc-beta");
        Guid deviceId = Guid.NewGuid();
        JsonElement pairData = await PairAsync(deviceId, customerId);
        string deviceJwt = pairData.GetProperty("access_token").GetString()!;
        string refreshToken = pairData.GetProperty("refresh_token").GetString()!;

        string alphaSession = await LoginAsync(deviceJwt, customerId, deviceId, "doc-alpha");
        string betaSession = await LoginAsync(deviceJwt, customerId, deviceId, "doc-beta");

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            "{}",
            providerSessionToken: alphaSession);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var (alphaMe, alphaBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: alphaSession);
        Assert.Equal(HttpStatusCode.Unauthorized, alphaMe.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(alphaBody));

        var (betaMe, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: betaSession);
        Assert.Equal(HttpStatusCode.OK, betaMe.StatusCode);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            DevicePairing pairing = await db.DevicePairings.AsNoTracking()
                .SingleAsync(item => item.DeviceId == deviceId && item.CustomerId == customerId);
            Assert.True(await db.DeviceSessions.AnyAsync(
                item => item.DevicePairingId == pairing.Id && item.RevokedAt == null));
            Assert.True(await db.RegistrationRecoveryCredentials.AnyAsync(
                item => item.DevicePairingId == pairing.Id && item.RevokedAt == null));
        }

        var (refreshResponse, refreshBody) = await RefreshAsync(refreshToken);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        string freshJwt = CorePushHttp.Data(refreshBody).GetProperty("access_token").GetString()!;

        string alphaAgain = await LoginAsync(freshJwt, customerId, deviceId, "doc-alpha");
        Assert.NotEqual(alphaSession, alphaAgain);
    }

    [Fact]
    public async Task FullLogout_RevokesEveryRegistrationCredential_AndLeavesOtherRegistrationsUntouched()
    {
        Guid clinicA = Guid.NewGuid();
        Guid clinicB = Guid.NewGuid();
        AuthTestSeed.SeedProvider(_factory.Services, customerId: clinicA, username: "doc-a");
        AuthTestSeed.SeedProvider(_factory.Services, customerId: clinicB, username: "doc-b");
        Guid deviceId = Guid.NewGuid();

        JsonElement pairA = await PairAsync(deviceId, clinicA);
        JsonElement pairB = await PairAsync(deviceId, clinicB);
        await LoginAsync(pairA.GetProperty("access_token").GetString()!, clinicA, deviceId, "doc-a");
        await LoginAsync(pairB.GetProperty("access_token").GetString()!, clinicB, deviceId, "doc-b");

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{pairA.GetProperty("refresh_token").GetString()}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Guid registrationA = (await LoadPairingAsync(deviceId, clinicA)).Id;
        Guid registrationB = (await LoadPairingAsync(deviceId, clinicB)).Id;

        Assert.False(await db.DeviceSessions.AnyAsync(s => s.DevicePairingId == registrationA && s.RevokedAt == null));
        Assert.False(await db.OperatorSessions.AnyAsync(s => s.DevicePairingId == registrationA && s.RevokedAt == null));
        Assert.False(await db.SessionRefreshTokens.AnyAsync(t => t.DevicePairingId == registrationA && t.RevokedAt == null));
        Assert.False(await db.RegistrationRecoveryCredentials.AnyAsync(c => c.DevicePairingId == registrationA && c.RevokedAt == null));

        Assert.True(await db.DeviceSessions.AnyAsync(s => s.DevicePairingId == registrationB && s.RevokedAt == null));
        Assert.True(await db.OperatorSessions.AnyAsync(s => s.DevicePairingId == registrationB && s.RevokedAt == null));
        Assert.True(await db.RegistrationRecoveryCredentials.AnyAsync(c => c.DevicePairingId == registrationB && c.RevokedAt == null));
    }

    [Fact]
    public async Task ProviderSessionIssuance_IsRefusedOnceTheRegistrationHasBeenRevoked()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        DeviceSessionTokens deviceSession = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            user.CustomerId,
            deviceId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ISessionRefreshTokenService refresh = scope.ServiceProvider.GetRequiredService<ISessionRefreshTokenService>();
        IOperatorSessionService providerSessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();

        await refresh.RevokeByRegistrationAsync(deviceSession.RegistrationId, "logout", CancellationToken.None);

        IssuedOperatorSession? issued = await providerSessions.IssueAsync(
            user.ProviderId,
            user.CustomerId,
            deviceSession.RegistrationId,
            deviceId,
            deviceSession.SessionId,
            user.OperatorId,
            CancellationToken.None);

        Assert.Null(issued);
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.False(await db.OperatorSessions.AnyAsync(s => s.DevicePairingId == deviceSession.RegistrationId));
    }

    [Fact]
    public async Task Unpair_RemovesEveryCredentialRowOfTheRegistration_InOneOperation()
    {
        Guid clinicA = Guid.NewGuid();
        Guid clinicB = Guid.NewGuid();
        AuthTestSeed.SeedProvider(_factory.Services, customerId: clinicA, username: "doc-a");
        AuthTestSeed.SeedProvider(_factory.Services, customerId: clinicB, username: "doc-b");
        Guid deviceId = Guid.NewGuid();

        JsonElement pairA = await PairAsync(deviceId, clinicA);
        JsonElement pairB = await PairAsync(deviceId, clinicB);
        string jwtA = pairA.GetProperty("access_token").GetString()!;
        await LoginAsync(jwtA, clinicA, deviceId, "doc-a");
        await LoginAsync(pairB.GetProperty("access_token").GetString()!, clinicB, deviceId, "doc-b");
        Guid registrationA = (await LoadPairingAsync(deviceId, clinicA)).Id;
        Guid registrationB = (await LoadPairingAsync(deviceId, clinicB)).Id;

        var (unpairResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            $$"""{ "customer_id": "{{clinicA}}", "device_id": "{{deviceId}}" }""",
            bearerToken: jwtA);
        Assert.Equal(HttpStatusCode.NoContent, unpairResponse.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.False(await db.DevicePairings.AnyAsync(p => p.Id == registrationA));
        Assert.False(await db.DeviceSessions.AnyAsync(s => s.DevicePairingId == registrationA));
        Assert.False(await db.OperatorSessions.AnyAsync(s => s.DevicePairingId == registrationA));
        Assert.False(await db.SessionRefreshTokens.AnyAsync(t => t.DevicePairingId == registrationA));
        Assert.False(await db.RegistrationRecoveryCredentials.AnyAsync(c => c.DevicePairingId == registrationA));

        Assert.True(await db.DeviceSessions.AnyAsync(s => s.DevicePairingId == registrationB && s.RevokedAt == null));
        Assert.True(await db.OperatorSessions.AnyAsync(s => s.DevicePairingId == registrationB && s.RevokedAt == null));
        Assert.True(await db.RegistrationRecoveryCredentials.AnyAsync(c => c.DevicePairingId == registrationB && c.RevokedAt == null));
    }

    private async Task<JsonElement> PairAsync(Guid deviceId, Guid customerId)
    {
        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return CorePushHttp.Data(body);
    }

    private Task<(HttpResponseMessage Response, JsonDocument Body)> RefreshAsync(string refreshToken) =>
        CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");

    private async Task<string> LoginAsync(string deviceJwt, Guid customerId, Guid deviceId, string username)
    {
        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "username": "{{username}}",
              "password": "{{AuthTestSeed.Password}}",
              "customer_id": "{{customerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: deviceJwt);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return CorePushHttp.Data(body).GetProperty("provider_session_token").GetString()!;
    }

    private async Task<DevicePairing> LoadPairingAsync(Guid deviceId, Guid customerId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return await db.DevicePairings.AsNoTracking()
            .SingleAsync(item => item.DeviceId == deviceId && item.CustomerId == customerId);
    }
}
