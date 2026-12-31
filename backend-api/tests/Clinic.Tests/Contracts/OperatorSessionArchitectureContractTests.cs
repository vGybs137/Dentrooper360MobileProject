using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Crypto;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

/// <summary>
/// P1-03 operator-session architecture: identity, independent sessions, lifecycle,
/// fail-closed legacy sessions and operator-aware audits.
/// </summary>
public sealed class OperatorSessionArchitectureContractTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();
    private readonly HttpClient _client;
    private readonly IProviderPasswordProtector _passwordProtector = new ProviderPasswordProtector();

    public OperatorSessionArchitectureContractTests()
    {
        _client = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task PairedDeviceWithoutOperatorSession_CannotAccessClinicalEndpoints()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        JsonElement pair = await PairAsync(deviceId, user.CustomerId);
        string deviceJwt = pair.GetProperty("access_token").GetString()!;

        var (pull, pullBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""{ "customer_id": "{{user.CustomerId}}", "last_pulled_at": 0 }""",
            bearerToken: deviceJwt);
        Assert.Equal(HttpStatusCode.Unauthorized, pull.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRequired, CorePushHttp.ErrorCodes(pullBody));

        var (me, meBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRequired, CorePushHttp.ErrorCodes(meBody));
    }

    [Fact]
    public async Task ValidOperatorSession_RetainsDeviceAndCustomerBinding()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        (string deviceJwt, string operatorToken, Guid operatorId) = await LoginAsync(user, deviceId);

        var (me, meBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        JsonElement profile = CorePushHttp.Data(meBody);
        Assert.Equal(user.ProviderId, profile.GetProperty("id").GetString());
        Assert.Equal(operatorId.ToString("D"), profile.GetProperty("operator_id").GetString());
        Assert.Equal(user.CustomerId.ToString(), profile.GetProperty("customer_id").GetString());

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        OperatorSession session = await db.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
        Assert.Equal(operatorId, session.OperatorId);
        Assert.Equal(user.ProviderId, session.ProviderId);
        Assert.Equal(deviceId, session.DeviceId);
        Assert.Equal(user.CustomerId, session.CustomerId);
        Assert.Null(session.RevokedAt);

        AuthAuditLog currentUser = await db.AuthAuditLogs
            .Where(item => item.EventType == nameof(AuthAuditEventType.CurrentUserSucceeded))
            .OrderByDescending(item => item.OccurredAt)
            .FirstAsync();
        Assert.Equal(operatorId, currentUser.OperatorId);
        Assert.Equal(user.ProviderId, currentUser.ProviderId);
    }

    [Fact]
    public async Task MissingOperatorIdentity_FailsClosedAndRevokesTheSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        (string deviceJwt, string operatorToken, _) = await LoginAsync(user, deviceId);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            OperatorSession session = await db.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
            session.OperatorId = Guid.Empty;
            await Assert.ThrowsAnyAsync<Exception>(() => db.SaveChangesAsync());
        }

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            await db.Database.OpenConnectionAsync();
            await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF;");
            await db.Database.ExecuteSqlRawAsync("PRAGMA ignore_check_constraints = ON;");
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE operator_sessions SET operator_id = {0} WHERE customer_id = {1}",
                Guid.Empty,
                user.CustomerId);
            await db.Database.ExecuteSqlRawAsync("PRAGMA ignore_check_constraints = OFF;");
            await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");
        }

        var (me, meBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionInvalid, CorePushHttp.ErrorCodes(meBody));

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        OperatorSession revoked = await verifyDb.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
        Assert.NotNull(revoked.RevokedAt);
        Assert.Equal("operator_identity_missing", revoked.RevocationReason);
    }

    [Fact]
    public async Task TwoOperatorsSharingAProvider_RemainIndependentlyIdentifiable()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId = await SeedSecondOperatorAsync(first, "bea", "other-secret");
        Guid deviceId = Guid.NewGuid();
        JsonElement pair = await PairAsync(deviceId, first.CustomerId);
        string deviceJwt = pair.GetProperty("access_token").GetString()!;

        string firstToken = await LoginUsernameAsync(deviceJwt, first.CustomerId, deviceId, AuthTestSeed.Username, AuthTestSeed.Password);
        string secondToken = await LoginUsernameAsync(deviceJwt, first.CustomerId, deviceId, "bea", "other-secret");
        Assert.NotEqual(firstToken, secondToken);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<OperatorSession> sessions = await db.OperatorSessions
            .Where(item => item.CustomerId == first.CustomerId && item.RevokedAt == null)
            .ToListAsync();
        Assert.Equal(2, sessions.Count);
        Assert.Contains(sessions, item => item.OperatorId == first.OperatorId && item.ProviderId == first.ProviderId);
        Assert.Contains(sessions, item => item.OperatorId == secondOperatorId && item.ProviderId == first.ProviderId);

        var (logout, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            "{}",
            providerSessionToken: firstToken);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var (firstMe, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: firstToken);
        var (secondMe, secondMeBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: secondToken);
        Assert.Equal(HttpStatusCode.Unauthorized, firstMe.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondMe.StatusCode);
        Assert.Equal(secondOperatorId.ToString("D"), CorePushHttp.Data(secondMeBody).GetProperty("operator_id").GetString());

        DevicePairing pairing = await db.DevicePairings.SingleAsync(item => item.DeviceId == deviceId);
        Assert.NotNull(pairing.PairedAt);

        AuthAuditLog logoutAudit = await db.AuthAuditLogs
            .Where(item => item.EventType == nameof(AuthAuditEventType.Logout))
            .OrderByDescending(item => item.OccurredAt)
            .FirstAsync();
        Assert.Equal(first.OperatorId, logoutAudit.OperatorId);
        Assert.Equal(first.ProviderId, logoutAudit.ProviderId);
    }

    [Fact]
    public async Task OperatorLogout_RevokesOnlyThatClinicalSessionAndKeepsPairing()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        JsonElement pair = await PairAsync(deviceId, user.CustomerId);
        string deviceJwt = pair.GetProperty("access_token").GetString()!;
        string operatorToken = await LoginUsernameAsync(
            deviceJwt,
            user.CustomerId,
            deviceId,
            AuthTestSeed.Username,
            AuthTestSeed.Password);

        var (logout, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            "{}",
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var (clinics, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: deviceJwt);
        Assert.Equal(HttpStatusCode.OK, clinics.StatusCode);

        var (me, meBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(meBody));
    }

    [Fact]
    public async Task DisabledExpiredLockedAndReassignedOperators_FailClosed()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        (string deviceJwt, string operatorToken, _) = await LoginAsync(user, deviceId);

        await MutateOperatorAsync(user.OperatorId, item => item.IsActive = false);
        var (disabled, disabledBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.Unauthorized, disabled.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(disabledBody));

        AuthTestUser expiredUser = AuthTestSeed.SeedProvider(_factory.Services);
        Guid expiredDevice = Guid.NewGuid();
        (string expiredJwt, string expiredToken, _) = await LoginAsync(expiredUser, expiredDevice);
        await MutateOperatorAsync(expiredUser.OperatorId, item =>
        {
            item.HasExpiry = true;
            item.ExpiresAt = _factory.Clock.GetUtcNow().AddMinutes(-1);
        });
        var (expired, expiredBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: expiredJwt,
            providerSessionToken: expiredToken);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(expiredBody));

        AuthTestUser lockedUser = AuthTestSeed.SeedProvider(_factory.Services);
        Guid lockedDevice = Guid.NewGuid();
        (string lockedJwt, string lockedToken, _) = await LoginAsync(lockedUser, lockedDevice);
        await MutateOperatorAsync(lockedUser.OperatorId, item =>
        {
            item.FailedLoginAttempts = 5;
            item.LockedUntil = _factory.Clock.GetUtcNow().AddMinutes(10);
        });
        var (locked, lockedBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: lockedJwt,
            providerSessionToken: lockedToken);
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.Contains(AuthErrorCodes.AccountLocked, CorePushHttp.ErrorCodes(lockedBody));

        AuthTestUser reassigned = AuthTestSeed.SeedProvider(_factory.Services);
        AuthTestUser otherProvider = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: reassigned.CustomerId,
            username: "other-doc");
        Guid reassignedDevice = Guid.NewGuid();
        (string reassignedJwt, string reassignedToken, _) = await LoginAsync(reassigned, reassignedDevice);
        await MutateOperatorAsync(reassigned.OperatorId, item => item.ProviderId = otherProvider.ProviderId);
        var (reassignedMe, reassignedBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: reassignedJwt,
            providerSessionToken: reassignedToken);
        Assert.Equal(HttpStatusCode.Unauthorized, reassignedMe.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(reassignedBody));
    }

    [Fact]
    public async Task CrossTenantAndCrossDeviceSessions_AreRejected()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory.Services);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceA = Guid.NewGuid();
        Guid deviceB = Guid.NewGuid();
        (string jwtA, string tokenA, _) = await LoginAsync(clinicA, deviceA);
        (string jwtB, _, _) = await LoginAsync(clinicB, deviceB);

        var (crossTenant, crossTenantBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: jwtB,
            providerSessionToken: tokenA);
        Assert.Equal(HttpStatusCode.Unauthorized, crossTenant.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionMismatch, CorePushHttp.ErrorCodes(crossTenantBody));

        JsonElement pairOtherDevice = await PairAsync(Guid.NewGuid(), clinicA.CustomerId);
        var (crossDevice, crossDeviceBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: pairOtherDevice.GetProperty("access_token").GetString(),
            providerSessionToken: tokenA);
        Assert.Equal(HttpStatusCode.Unauthorized, crossDevice.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionMismatch, CorePushHttp.ErrorCodes(crossDeviceBody));

        _ = jwtA;
    }

    [Fact]
    public async Task SessionExpirationAndActivityUpdates_FollowExistingLifetimes()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        JsonElement pair = await PairAsync(deviceId, user.CustomerId);
        string deviceJwt = pair.GetProperty("access_token").GetString()!;
        string refreshToken = pair.GetProperty("refresh_token").GetString()!;
        string operatorToken = await LoginUsernameAsync(
            deviceJwt,
            user.CustomerId,
            deviceId,
            AuthTestSeed.Username,
            AuthTestSeed.Password);

        DateTimeOffset initialExpires;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            OperatorSession session = await db.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
            initialExpires = session.ExpiresAt;
        }

        _factory.Clock.Advance(TimeSpan.FromDays(1));
        var (refresh, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        string refreshedJwt = CorePushHttp.Data(refreshBody).GetProperty("access_token").GetString()!;
        string rotatedRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            OperatorSession untouched = await db.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
            Assert.Equal(initialExpires, untouched.ExpiresAt);
        }

        var (me, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: refreshedJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            OperatorSession touched = await db.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
            Assert.True(touched.ExpiresAt > initialExpires);
        }

        _factory.Clock.Advance(TimeSpan.FromDays(7).Add(TimeSpan.FromSeconds(1)));
        var (refreshAgain, refreshAgainBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefresh}}" }""");
        Assert.Equal(HttpStatusCode.OK, refreshAgain.StatusCode);
        var (expired, expiredBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: CorePushHttp.Data(refreshAgainBody).GetProperty("access_token").GetString(),
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionExpired, CorePushHttp.ErrorCodes(expiredBody));
    }

    [Fact]
    public async Task SelectingAnotherClinicProvider_DoesNotChangeTheAuthenticatedOperator()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        (string deviceJwt, string operatorToken, Guid operatorId) = await LoginAsync(user, deviceId);

        var (clinics, clinicsBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: deviceJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.OK, clinics.StatusCode);

        var (me, meBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: operatorToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(operatorId.ToString("D"), CorePushHttp.Data(meBody).GetProperty("operator_id").GetString());
        Assert.Equal(user.ProviderId, CorePushHttp.Data(meBody).GetProperty("id").GetString());
        _ = clinicsBody;
    }

    private async Task<(string DeviceJwt, string OperatorToken, Guid OperatorId)> LoginAsync(
        AuthTestUser user,
        Guid deviceId)
    {
        JsonElement pair = await PairAsync(deviceId, user.CustomerId);
        string deviceJwt = pair.GetProperty("access_token").GetString()!;
        string operatorToken = await LoginUsernameAsync(
            deviceJwt,
            user.CustomerId,
            deviceId,
            AuthTestSeed.Username,
            AuthTestSeed.Password);
        return (deviceJwt, operatorToken, user.OperatorId);
    }

    private async Task<string> LoginUsernameAsync(
        string deviceJwt,
        Guid customerId,
        Guid deviceId,
        string username,
        string password)
    {
        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "username": "{{username}}",
              "password": "{{password}}",
              "customer_id": "{{customerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: deviceJwt);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return CorePushHttp.Data(body).GetProperty("provider_session_token").GetString()!;
    }

    private async Task<JsonElement> PairAsync(Guid deviceId, Guid customerId)
    {
        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return CorePushHttp.Data(body);
    }

    private async Task<Guid> SeedSecondOperatorAsync(AuthTestUser first, string username, string password)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Guid operatorId = AuthTestSeed.SeedLinkedOperator(
            db,
            first.CustomerId,
            first.ProviderId,
            username,
            Protect(password),
            _factory.Clock.GetUtcNow(),
            coreId: $"op-{username}");
        await db.SaveChangesAsync();
        return operatorId;
    }

    private async Task MutateOperatorAsync(Guid operatorId, Action<Operator> mutate)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == operatorId);
        mutate(operatorAccount);
        await db.SaveChangesAsync();
    }

    private string Protect(string password) =>
        _passwordProtector.NormalizeCoreSha256Hex(_passwordProtector.ComputeCoreSha256Hex(password));
}
