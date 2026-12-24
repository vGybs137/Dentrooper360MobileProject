using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Auth;

/// <summary>
/// Isolated SQL Server integration tests verifying Phase 1 + Phase 2 relational
/// transaction atomicity, concurrency, reuse detection, mid-transaction rollback,
/// registration recovery, and provider session independence.
/// Guarded by CLINIC_SYNC_SQL_INTEGRATION=1 and backed by an ephemeral synthetic
/// catalog Dentrooper360_AuthPhase2Test_&lt;32hex&gt; that is dropped on disposal.
/// </summary>
public sealed class Phase2SqlServerAuthIntegrationTests : IClassFixture<SqlServerAuthWebApplicationFactory>
{
    private readonly SqlServerAuthWebApplicationFactory _factory;

    public Phase2SqlServerAuthIntegrationTests(SqlServerAuthWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [SqlServerAuthFact]
    public async Task SqlServer_ConcurrentRefreshRotation_AllowsSingleWinnerAndRevokesFamilyAndRecoveryOnReuse()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);

        JsonElement pairData = CorePushHttp.Data(pairBody);
        string deviceAccess = pairData.GetProperty("access_token").GetString()!;
        string initialRefresh = pairData.GetProperty("refresh_token").GetString()!;
        string initialRecovery = pairData.GetProperty("registration_recovery_token").GetString()!;

        string providerToken = await LoginProviderAsync(client, deviceAccess, user.CustomerId, deviceId, AuthTestSeed.Username);

        const int concurrency = 10;
        Task<(HttpResponseMessage Response, JsonDocument Body)>[] raceTasks = Enumerable
            .Range(0, concurrency)
            .Select(_ => CorePushHttp.PostJsonAsync(
                client,
                "/api/auth/refresh",
                $$"""{ "refresh_token": "{{initialRefresh}}", "device_id": "{{deviceId}}" }"""))
            .ToArray();

        (HttpResponseMessage Response, JsonDocument Body)[] results = await Task.WhenAll(raceTasks);

        int winners = results.Count(r => r.Response.StatusCode == HttpStatusCode.OK);
        int reuseErrors = results.Count(r =>
            r.Response.StatusCode == HttpStatusCode.Unauthorized &&
            CorePushHttp.ErrorCodes(r.Body).Contains(AuthErrorCodes.RefreshTokenReuseDetected));

        Assert.Equal(1, winners);
        Assert.Equal(concurrency - 1, reuseErrors);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            DevicePairing pairing = await db.DevicePairings
                .AsNoTracking()
                .SingleAsync(p => p.DeviceId == deviceId && p.CustomerId == user.CustomerId);

            Assert.Empty(await db.DeviceSessions
                .AsNoTracking()
                .Where(s => s.DevicePairingId == pairing.Id && s.RevokedAt == null)
                .ToListAsync());
            Assert.Empty(await db.SessionRefreshTokens
                .AsNoTracking()
                .Where(t => t.DevicePairingId == pairing.Id && t.RevokedAt == null)
                .ToListAsync());
            Assert.Empty(await db.ProviderSessions
                .AsNoTracking()
                .Where(p => p.DevicePairingId == pairing.Id && p.RevokedAt == null)
                .ToListAsync());
            Assert.Empty(await db.RegistrationRecoveryCredentials
                .AsNoTracking()
                .Where(c => c.DevicePairingId == pairing.Id && c.RevokedAt == null)
                .ToListAsync());
        }

        // Compromised registration cannot bypass reuse revocation via recovery credential
        var (recoveryAfterReuse, recoveryBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{initialRecovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.Unauthorized, recoveryAfterReuse.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(recoveryBody));

        var (meAfterReuse, meBody) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: deviceAccess,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterReuse.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(meBody));
    }

    [SqlServerAuthFact]
    public async Task SqlServer_ConcurrentProviderLoginAndFullDeviceLogout_NeverLeavesAnActiveProviderSession()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);
        JsonElement pairData = CorePushHttp.Data(pairBody);
        string deviceAccess = pairData.GetProperty("access_token").GetString()!;
        string refreshToken = pairData.GetProperty("refresh_token").GetString()!;

        string loginJson = $$"""
            {
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}",
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}"
            }
            """;

        List<Task<(HttpResponseMessage Response, JsonDocument Body)>> tasks = Enumerable
            .Range(0, 8)
            .Select(_ => CorePushHttp.PostJsonAsync(client, "/api/auth/login", loginJson, bearerToken: deviceAccess))
            .ToList();
        tasks.Insert(4, CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{refreshToken}}" }"""));

        await Task.WhenAll(tasks);
        Assert.Equal(HttpStatusCode.NoContent, (await tasks[4]).Response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DevicePairing pairing = await db.DevicePairings
            .AsNoTracking()
            .SingleAsync(p => p.DeviceId == deviceId && p.CustomerId == user.CustomerId);

        Assert.Empty(await db.ProviderSessions
            .AsNoTracking()
            .Where(p => p.DevicePairingId == pairing.Id && p.RevokedAt == null)
            .ToListAsync());
        Assert.Empty(await db.DeviceSessions
            .AsNoTracking()
            .Where(s => s.DevicePairingId == pairing.Id && s.RevokedAt == null)
            .ToListAsync());
        Assert.Empty(await db.RegistrationRecoveryCredentials
            .AsNoTracking()
            .Where(c => c.DevicePairingId == pairing.Id && c.RevokedAt == null)
            .ToListAsync());
    }

    [SqlServerAuthFact]
    public async Task SqlServer_ConcurrentRefreshRotationAndLogoutRevocation_LeavesEntireFamilyRevoked()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        Guid customerId = Guid.NewGuid();

        var (verifyResp, verifyBody) = await CorePushHttp.GetJsonAsync(
            client,
            $"/api/auth/verify-customer?customerId={customerId}&productId=dentrooper360&installationId=sql-node-01",
            apiKey: SqlServerAuthWebApplicationFactory.TestCrmApiKey);
        Assert.Equal(HttpStatusCode.OK, verifyResp.StatusCode);

        string refreshToken = CorePushHttp.Data(verifyBody).GetProperty("refresh_token").GetString()!;

        Task<(HttpResponseMessage Response, JsonDocument Body)> rotateTask = CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        Task<(HttpResponseMessage Response, JsonDocument Body)> logoutTask = CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");

        await Task.WhenAll(rotateTask, logoutTask);
        var logoutResult = await logoutTask;
        Assert.Equal(HttpStatusCode.NoContent, logoutResult.Response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        CoreSession session = await db.CoreSessions
            .AsNoTracking()
            .SingleAsync(s => s.CustomerId == customerId);
        Assert.NotNull(session.RevokedAt);

        List<SessionRefreshToken> unrevokedTokens = await db.SessionRefreshTokens
            .AsNoTracking()
            .Where(t => t.SessionId == session.Id && t.RevokedAt == null)
            .ToListAsync();
        Assert.Empty(unrevokedTokens);
    }

    [SqlServerAuthFact]
    public async Task SqlServer_ConcurrentRegistrationRecovery_AllowsSingleConsumptionAndRevokesAllCredentialsOnReuse()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);

        JsonElement pairData = CorePushHttp.Data(pairBody);
        string recoveryToken = pairData.GetProperty("registration_recovery_token").GetString()!;

        // Expire the DeviceSession naturally (31 days > 30-day inactivity window)
        _factory.Time.Advance(TimeSpan.FromDays(31));

        const int concurrency = 8;
        Task<(HttpResponseMessage Response, JsonDocument Body)>[] raceTasks = Enumerable
            .Range(0, concurrency)
            .Select(_ => CorePushHttp.PostJsonAsync(
                client,
                "/api/auth/recover-registration",
                $$"""
                {
                  "customer_id": "{{user.CustomerId}}",
                  "device_id": "{{deviceId}}",
                  "recovery_token": "{{recoveryToken}}"
                }
                """))
            .ToArray();

        (HttpResponseMessage Response, JsonDocument Body)[] results = await Task.WhenAll(raceTasks);

        int winners = results.Count(r => r.Response.StatusCode == HttpStatusCode.OK);
        int reuseErrors = results.Count(r =>
            r.Response.StatusCode == HttpStatusCode.Unauthorized &&
            CorePushHttp.ErrorCodes(r.Body).Contains(AuthErrorCodes.RecoveryCredentialReuseDetected));

        Assert.Equal(1, winners);
        Assert.Equal(concurrency - 1, reuseErrors);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DevicePairing pairing = await db.DevicePairings
            .AsNoTracking()
            .SingleAsync(p => p.DeviceId == deviceId && p.CustomerId == user.CustomerId);

        Assert.Empty(await db.RegistrationRecoveryCredentials
            .AsNoTracking()
            .Where(c => c.DevicePairingId == pairing.Id && c.RevokedAt == null)
            .ToListAsync());
        Assert.Empty(await db.DeviceSessions
            .AsNoTracking()
            .Where(s => s.DevicePairingId == pairing.Id && s.RevokedAt == null)
            .ToListAsync());
        Assert.Empty(await db.SessionRefreshTokens
            .AsNoTracking()
            .Where(t => t.DevicePairingId == pairing.Id && t.RevokedAt == null)
            .ToListAsync());
    }

    [SqlServerAuthFact]
    public async Task SqlServer_MidTransactionFailureDuringRefreshAndRecovery_RollsBackAllPrecedingUpdates()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);

        JsonElement pairData = CorePushHttp.Data(pairBody);
        string initialRefresh = pairData.GetProperty("refresh_token").GetString()!;
        string initialRecovery = pairData.GetProperty("registration_recovery_token").GetString()!;
        string initialRefreshHash = RefreshTokenGenerator.HashToken(initialRefresh);
        string initialRecoveryHash = RefreshTokenGenerator.HashToken(initialRecovery);

        // 1. Arm SaveChanges failure during refresh rotation AFTER ExecuteUpdateAsync(ConsumedAt, LastActivityAt)
        _factory.SaveFailureInterceptor.ArmSingleFailure();
        using (IServiceScope failRefreshScope = _factory.Services.CreateScope())
        {
            ISessionRefreshTokenService refreshService =
                failRefreshScope.ServiceProvider.GetRequiredService<ISessionRefreshTokenService>();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                refreshService.RotateAsync(initialRefresh, CancellationToken.None));
        }

        // Verify SQL Server rolled back ConsumedAt/RevokedAt on the initial refresh token
        using (IServiceScope checkRefreshScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = checkRefreshScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            SessionRefreshToken storedToken = await db.SessionRefreshTokens
                .AsNoTracking()
                .SingleAsync(t => t.TokenHash == initialRefreshHash);

            Assert.Null(storedToken.ConsumedAt);
            Assert.Null(storedToken.RevokedAt);
            Assert.Null(storedToken.ReplacedByTokenId);
        }

        // Subsequent refresh succeeds cleanly because rollback left no partial consumption
        var (retryRefreshResp, retryRefreshBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{initialRefresh}}" }""");
        Assert.Equal(HttpStatusCode.OK, retryRefreshResp.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(CorePushHttp.Data(retryRefreshBody).GetProperty("refresh_token").GetString()));

        // 2. Expire the DeviceSession (31d), arm SaveChanges failure during recovery AFTER ExecuteUpdateAsync
        _factory.Time.Advance(TimeSpan.FromDays(31));
        _factory.SaveFailureInterceptor.ArmSingleFailure();

        using (IServiceScope failRecoveryScope = _factory.Services.CreateScope())
        {
            IRegistrationRecoveryCredentialService recoveryService =
                failRecoveryScope.ServiceProvider.GetRequiredService<IRegistrationRecoveryCredentialService>();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                recoveryService.RecoverExpiredSessionAsync(
                    user.CustomerId,
                    deviceId,
                    initialRecovery,
                    CancellationToken.None));
        }

        // Verify SQL Server rolled back ConsumedAt/RevokedAt on the recovery credential AND DeviceSession
        using (IServiceScope checkRecoveryScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = checkRecoveryScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            RegistrationRecoveryCredential storedCredential = await db.RegistrationRecoveryCredentials
                .AsNoTracking()
                .SingleAsync(c => c.CredentialHash == initialRecoveryHash);

            Assert.Null(storedCredential.ConsumedAt);
            Assert.Null(storedCredential.RevokedAt);
            Assert.Null(storedCredential.ReplacedByCredentialId);

            DeviceSession storedSession = await db.DeviceSessions
                .AsNoTracking()
                .SingleAsync(s => s.DevicePairingId == storedCredential.DevicePairingId);
            Assert.Null(storedSession.RevokedAt);
        }

        // Subsequent HTTP recovery succeeds cleanly!
        var (retryRecoverResp, retryRecoverBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{initialRecovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.OK, retryRecoverResp.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(
            CorePushHttp.Data(retryRecoverBody).GetProperty("registration_recovery_token").GetString()));
    }

    [SqlServerAuthFact]
    public async Task SqlServer_ProviderSessionIndependence_LogoutDeactivationMembershipAndUnpairLifecycle()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        Guid clinicACustomerId = Guid.NewGuid();
        Guid clinicBCustomerId = Guid.NewGuid();

        AuthTestUser providerA1 = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: clinicACustomerId,
            username: "dr-one");
        AuthTestUser providerA2 = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: clinicACustomerId,
            username: "dr-two");
        AuthTestUser providerB1 = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: clinicBCustomerId,
            username: "dr-one");

        // Seed explicit membership for providerA2 so we can test membership deactivation
        Guid membershipId = Guid.NewGuid();
        using (IServiceScope seedScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = seedScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            DateTimeOffset now = _factory.Time.GetUtcNow();
            db.ProviderClinicMemberships.Add(new ProviderClinicMembership
            {
                Id = membershipId,
                AccountId = Guid.NewGuid(),
                CustomerId = clinicACustomerId,
                ProviderId = providerA2.ProviderId,
                ClinicDisplayName = "Clinic Alpha",
                SyncScope = MobileSyncScope.FullClinic,
                ScopeVersion = 1,
                IsActive = true,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            });
            await db.SaveChangesAsync();
        }

        Guid deviceId = Guid.NewGuid();

        // Pair Clinic A and Clinic B on the same physical device
        var (_, pairABody) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, clinicACustomerId));
        JsonElement pairAData = CorePushHttp.Data(pairABody);
        string accessA = pairAData.GetProperty("access_token").GetString()!;
        string refreshA = pairAData.GetProperty("refresh_token").GetString()!;

        var (_, pairBBody) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, clinicBCustomerId));
        JsonElement pairBData = CorePushHttp.Data(pairBBody);
        string accessB = pairBData.GetProperty("access_token").GetString()!;
        string refreshB = pairBData.GetProperty("refresh_token").GetString()!;
        string recoveryB = pairBData.GetProperty("registration_recovery_token").GetString()!;

        // Two providers log in concurrently on Clinic A's registration
        string pSessionA1 = await LoginProviderAsync(client, accessA, clinicACustomerId, deviceId, "dr-one");
        string pSessionA2 = await LoginProviderAsync(client, accessA, clinicACustomerId, deviceId, "dr-two");
        string pSessionB1 = await LoginProviderAsync(client, accessB, clinicBCustomerId, deviceId, "dr-one");

        // Cross-registration provider session presentation fails with PROVIDER_SESSION_MISMATCH
        var (crossRegMe, crossRegBody) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: accessB,
            providerSessionToken: pSessionA1);
        Assert.Equal(HttpStatusCode.Unauthorized, crossRegMe.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionMismatch, CorePushHttp.ErrorCodes(crossRegBody));

        // Provider A1 logs out -> revokes ONLY pSessionA1; preserves pSessionA2, DeviceSession A, refreshA, and allows immediate re-login!
        var (logoutA1, _) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/logout",
            "{}",
            providerSessionToken: pSessionA1);
        Assert.Equal(HttpStatusCode.NoContent, logoutA1.StatusCode);

        var (meA1AfterLogout, meA1Body) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: accessA,
            providerSessionToken: pSessionA1);
        Assert.Equal(HttpStatusCode.Unauthorized, meA1AfterLogout.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(meA1Body));

        var (meA2StillValid, _) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: accessA,
            providerSessionToken: pSessionA2);
        Assert.Equal(HttpStatusCode.OK, meA2StillValid.StatusCode);

        // Provider A1 logs back in WITHOUT re-pairing!
        string pSessionA1Reissued = await LoginProviderAsync(client, accessA, clinicACustomerId, deviceId, "dr-one");
        Assert.NotEqual(pSessionA1, pSessionA1Reissued);

        // Deactivate providerA2's membership -> pSessionA2 fails immediately with PROVIDER_DEACTIVATED
        using (IServiceScope deactivateScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = deactivateScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            ProviderClinicMembership membership = await db.ProviderClinicMemberships
                .SingleAsync(m => m.Id == membershipId);
            membership.IsActive = false;
            await db.SaveChangesAsync();
        }

        var (meA2Deactivated, meA2DeactivatedBody) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: accessA,
            providerSessionToken: pSessionA2);
        Assert.Equal(HttpStatusCode.Unauthorized, meA2Deactivated.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderDeactivated, CorePushHttp.ErrorCodes(meA2DeactivatedBody));

        // Cross-registration switch-clinic attempt with Clinic A's refresh_token targeting Clinic B -> 403 and preserves refreshA
        var (badSwitch, badSwitchBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{clinicBCustomerId}}",
              "device_id": "{{deviceId}}",
              "refresh_token": "{{refreshA}}"
            }
            """,
            bearerToken: accessA);
        Assert.Equal(HttpStatusCode.Forbidden, badSwitch.StatusCode);
        Assert.Contains(AuthErrorCodes.ClinicSwitchForbidden, CorePushHttp.ErrorCodes(badSwitchBody));

        // Valid switch to Clinic B using Clinic B's own refresh_token -> rotates Clinic B, preserves Clinic A
        var (goodSwitch, goodSwitchBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{clinicBCustomerId}}",
              "device_id": "{{deviceId}}",
              "refresh_token": "{{refreshB}}"
            }
            """,
            bearerToken: accessA);
        Assert.Equal(HttpStatusCode.OK, goodSwitch.StatusCode);
        string rotatedAccessB = CorePushHttp.Data(goodSwitchBody).GetProperty("access_token").GetString()!;
        string rotatedRefreshB = CorePushHttp.Data(goodSwitchBody).GetProperty("refresh_token").GetString()!;

        // Unpair Clinic B -> revokes and purges ALL Clinic B sessions/refresh/provider/recovery credentials while preserving Clinic A!
        var (unpairB, _) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/unpair-clinic",
            $$"""
            {
              "customer_id": "{{clinicBCustomerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: rotatedAccessB);
        Assert.Equal(HttpStatusCode.NoContent, unpairB.StatusCode);

        var (meB1AfterUnpair, meB1Body) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: rotatedAccessB,
            providerSessionToken: pSessionB1);
        Assert.Equal(HttpStatusCode.Unauthorized, meB1AfterUnpair.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidAccessToken, CorePushHttp.ErrorCodes(meB1Body));

        var (refreshBAfterUnpair, refreshBBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefreshB}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, refreshBAfterUnpair.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(refreshBBody));

        var (recoverBAfterUnpair, recoverBBody) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{clinicBCustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{recoveryB}}"
            }
            """);
        Assert.Equal(HttpStatusCode.Unauthorized, recoverBAfterUnpair.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRecoveryCredential, CorePushHttp.ErrorCodes(recoverBBody));

        using (IServiceScope verifyUnpairScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = verifyUnpairScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Assert.False(await db.DevicePairings.AnyAsync(p => p.DeviceId == deviceId && p.CustomerId == clinicBCustomerId));
            Assert.False(await db.DeviceSessions.AnyAsync(s => s.DeviceId == deviceId && s.CustomerId == clinicBCustomerId));
            Assert.False(await db.SessionRefreshTokens.AnyAsync(t => t.DeviceId == deviceId && t.CustomerId == clinicBCustomerId));
            Assert.False(await db.ProviderSessions.AnyAsync(p => p.DeviceId == deviceId && p.CustomerId == clinicBCustomerId));
            Assert.False(await db.RegistrationRecoveryCredentials.AnyAsync(c => c.DeviceId == deviceId && c.CustomerId == clinicBCustomerId));
        }

        // Clinic A's DeviceSession + ProviderSession + RefreshToken remain completely valid!
        var (meA1StillValid, _) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: accessA,
            providerSessionToken: pSessionA1Reissued);
        Assert.Equal(HttpStatusCode.OK, meA1StillValid.StatusCode);

        var (refreshAStillValid, _) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshA}}" }""");
        Assert.Equal(HttpStatusCode.OK, refreshAStillValid.StatusCode);
    }

    [SqlServerAuthFact]
    public async Task SqlServer_QrRepairEpochIsolation_And_AtomicDeviceMismatchRevocation()
    {
        using HttpClient client = _factory.CreateAuthorizedTestClient();
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (_, pair1Body) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        JsonElement pair1Data = CorePushHttp.Data(pair1Body);
        string epoch1Refresh0 = pair1Data.GetProperty("refresh_token").GetString()!;
        string epoch1Recovery0 = pair1Data.GetProperty("registration_recovery_token").GetString()!;

        var (rot1Resp, rot1Body) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{epoch1Refresh0}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.OK, rot1Resp.StatusCode);
        string epoch1Refresh1 = CorePushHttp.Data(rot1Body).GetProperty("refresh_token").GetString()!;

        _factory.Time.Advance(TimeSpan.FromDays(31));
        var (rec1Resp, _) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{epoch1Recovery0}}"
            }
            """);
        Assert.Equal(HttpStatusCode.OK, rec1Resp.StatusCode);

        // QR Re-pair starts Epoch 2
        var (pair2Resp, pair2Body) = await CorePushHttp.PostPairAsync(
            client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pair2Resp.StatusCode);
        JsonElement pair2Data = CorePushHttp.Data(pair2Body);
        string epoch2Jwt = pair2Data.GetProperty("access_token").GetString()!;
        string epoch2Refresh = pair2Data.GetProperty("refresh_token").GetString()!;
        string epoch2Provider = await LoginProviderAsync(client, epoch2Jwt, user.CustomerId, deviceId, AuthTestSeed.Username);

        // Historical logout + consumed token replays from Epoch 1 must NOT touch Epoch 2
        await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{epoch1Refresh1}}" }""");
        await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{epoch1Refresh0}}", "device_id": "{{deviceId}}" }""");
        await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{epoch1Recovery0}}"
            }
            """);

        var (meEpoch2, _) = await CorePushHttp.GetJsonAsync(
            client,
            "/api/auth/me",
            bearerToken: epoch2Jwt,
            providerSessionToken: epoch2Provider);
        Assert.Equal(HttpStatusCode.OK, meEpoch2.StatusCode);

        // Mismatched device_id on Epoch 2 refresh atomically revokes Epoch 2 without inserting a rotated token
        int countBefore;
        using (IServiceScope s1 = _factory.Services.CreateScope())
        {
            ClinicDbContext db = s1.ServiceProvider.GetRequiredService<ClinicDbContext>();
            countBefore = await db.SessionRefreshTokens.CountAsync(t => t.CustomerId == user.CustomerId && t.DeviceId == deviceId);
        }

        var (mismatchResp, _) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{epoch2Refresh}}", "device_id": "{{Guid.NewGuid()}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, mismatchResp.StatusCode);

        using IServiceScope s2 = _factory.Services.CreateScope();
        ClinicDbContext dbAfter = s2.ServiceProvider.GetRequiredService<ClinicDbContext>();
        int countAfter = await dbAfter.SessionRefreshTokens.CountAsync(t => t.CustomerId == user.CustomerId && t.DeviceId == deviceId);
        Assert.Equal(countBefore, countAfter);
        Assert.False(await dbAfter.DeviceSessions.AnyAsync(s => s.CustomerId == user.CustomerId && s.DeviceId == deviceId && s.RevokedAt == null));
        Assert.False(await dbAfter.ProviderSessions.AnyAsync(p => p.CustomerId == user.CustomerId && p.DeviceId == deviceId && p.RevokedAt == null));
        Assert.False(await dbAfter.RegistrationRecoveryCredentials.AnyAsync(c => c.CustomerId == user.CustomerId && c.DeviceId == deviceId && c.RevokedAt == null));
    }

    private static async Task<string> LoginProviderAsync(
        HttpClient client,
        string deviceBearer,
        Guid customerId,
        Guid deviceId,
        string username)
    {
        var (response, body) = await CorePushHttp.PostJsonAsync(
            client,
            "/api/auth/login",
            $$"""
            {
              "username": "{{username}}",
              "password": "{{AuthTestSeed.Password}}",
              "customer_id": "{{customerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: deviceBearer);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return CorePushHttp.Data(body).GetProperty("provider_session_token").GetString()!;
    }
}
