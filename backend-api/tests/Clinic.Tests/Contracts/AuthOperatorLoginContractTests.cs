using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Crypto;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class AuthOperatorLoginContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly IProviderPasswordProtector _passwordProtector = new ProviderPasswordProtector();

    public AuthOperatorLoginContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Login_ValidOperator_IssuesSessionBoundToOperatorAndLinkedProvider()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement profile = CorePushHttp.Data(body);
        Assert.Equal(user.ProviderId, profile.GetProperty("id").GetString());
        Assert.Equal(user.OperatorId.ToString("D"), profile.GetProperty("operator_id").GetString());
        Assert.False(profile.TryGetProperty("password", out _));
        Assert.DoesNotContain("secret", body.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        OperatorSession session = await db.OperatorSessions.SingleAsync(item => item.CustomerId == user.CustomerId);
        Assert.Equal(user.OperatorId, session.OperatorId);
        Assert.Equal(user.ProviderId, session.ProviderId);

        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        Assert.Equal(0, operatorAccount.FailedLoginAttempts);
        Assert.Null(operatorAccount.LockedUntil);
        Assert.NotNull(operatorAccount.LastSuccessfulLoginAt);
        Assert.False(operatorAccount.IsLocked);

        AuthAuditLog successAudit = await db.AuthAuditLogs.SingleAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EventType == nameof(AuthAuditEventType.LoginSucceeded));
        Assert.Equal(user.OperatorId, successAudit.OperatorId);
        Assert.Equal(user.ProviderId, successAudit.ProviderId);
        Assert.True(successAudit.Succeeded);
        Assert.DoesNotContain("secret", successAudit.MetadataJson ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_InvalidCredentials_Returns401WithoutProviderFallback()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Provider provider = await db.Providers.SingleAsync(item => item.Id == user.ProviderId);
            provider.Username = "provider-only";
            provider.Password = Protect("provider-secret");
            await db.SaveChangesAsync();
        }

        var (wrongPassword, wrongBody) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, "wrong");
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(wrongBody));

        var (providerUsername, providerBody) = await LoginAsync(user.CustomerId, "provider-only", "provider-secret");
        Assert.Equal(HttpStatusCode.Unauthorized, providerUsername.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(providerBody));

        using IServiceScope auditScope = _factory.Services.CreateScope();
        ClinicDbContext auditDb = auditScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        AuthAuditLog failureAudit = await auditDb.AuthAuditLogs
            .Where(item =>
                item.CustomerId == user.CustomerId &&
                item.EventType == nameof(AuthAuditEventType.LoginFailed) &&
                item.OperatorId == user.OperatorId)
            .OrderByDescending(item => item.OccurredAt)
            .FirstAsync();
        Assert.Equal(user.ProviderId, failureAudit.ProviderId);
        Assert.False(failureAudit.Succeeded);
    }

    [Fact]
    public async Task Login_CaseInsensitiveUsername_AuthenticatesTheSameOperator()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, "ADA", AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(user.OperatorId.ToString("D"), CorePushHttp.Data(body).GetProperty("operator_id").GetString());
    }

    [Fact]
    public async Task Login_UnresolvedUsername_LeavesOperatorAuditAttributionNull()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, "missing", AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(body));

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        AuthAuditLog failureAudit = await db.AuthAuditLogs.SingleAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EventType == nameof(AuthAuditEventType.LoginFailed));
        Assert.Null(failureAudit.OperatorId);
        Assert.Null(failureAudit.ProviderId);
    }

    [Fact]
    public async Task Login_DisabledOperator_IsRejected()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(user.OperatorId, item => item.IsActive = false);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Login_AccountDisabledOperator_IsRejected()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(user.OperatorId, item => item.IsAccountEnabled = false);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Login_CoreLockedOperator_IsRejectedIndependentlyOfMobileLockout()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(user.OperatorId, item =>
        {
            item.IsLocked = true;
            item.FailedLoginAttempts = 0;
            item.LockedUntil = null;
        });

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.AccountLocked, CorePushHttp.ErrorCodes(body));

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        Assert.True(operatorAccount.IsLocked);
        Assert.Equal(0, operatorAccount.FailedLoginAttempts);
        Assert.Null(operatorAccount.LockedUntil);
    }

    [Fact]
    public async Task Login_ExpiredOperator_IsRejected()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(user.OperatorId, item =>
        {
            item.HasExpiry = true;
            item.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        });

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Login_UnlinkedOperator_IsRejected()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(user.OperatorId, item => item.ProviderId = null);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderDeactivated, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Login_MissingSpecialty_DoesNotBlockValidOperator()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(user.OperatorId.ToString("D"), CorePushHttp.Data(body).GetProperty("operator_id").GetString());
    }

    [Fact]
    public async Task Login_DuplicateUsernamesInSameCustomer_FailClosed()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            DateTimeOffset now = _factory.Services.GetRequiredService<TimeProvider>().GetUtcNow();
            AuthTestSeed.SeedLinkedOperator(
                db,
                user.CustomerId,
                user.ProviderId,
                AuthTestSeed.Username,
                Protect(AuthTestSeed.Password),
                now,
                coreId: "dup-2");
            await db.SaveChangesAsync();
        }

        var (response, body) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(body));

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.All(
            await verifyDb.Operators.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item => Assert.Equal(0, item.FailedLoginAttempts));

        AuthAuditLog failureAudit = await verifyDb.AuthAuditLogs.SingleAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EventType == nameof(AuthAuditEventType.LoginFailed));
        Assert.Null(failureAudit.OperatorId);
        Assert.Null(failureAudit.ProviderId);
    }

    [Fact]
    public async Task Login_SameUsernameInAnotherCustomer_DoesNotAuthenticateForeignOperator()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(clinicB.OperatorId, item =>
            item.Password = Protect("other-secret"));

        var (foreign, foreignBody) = await LoginAsync(clinicA.CustomerId, AuthTestSeed.Username, "other-secret");
        Assert.Equal(HttpStatusCode.Unauthorized, foreign.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidCredentials, CorePushHttp.ErrorCodes(foreignBody));

        var (own, ownBody) = await LoginAsync(clinicA.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal(clinicA.OperatorId.ToString("D"), CorePushHttp.Data(ownBody).GetProperty("operator_id").GetString());
    }

    [Fact]
    public async Task Login_TwoOperatorsSharingOneProvider_RemainIndependent()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory);
        Guid secondOperatorId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            DateTimeOffset now = _factory.Services.GetRequiredService<TimeProvider>().GetUtcNow();
            secondOperatorId = AuthTestSeed.SeedLinkedOperator(
                db,
                first.CustomerId,
                first.ProviderId,
                "bea",
                Protect("other-secret"),
                now,
                coreId: "op-bea");
            await db.SaveChangesAsync();
        }

        var (firstLogin, firstBody) = await LoginAsync(first.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);
        Assert.Equal(first.OperatorId.ToString("D"), CorePushHttp.Data(firstBody).GetProperty("operator_id").GetString());
        Assert.Equal(first.ProviderId, CorePushHttp.Data(firstBody).GetProperty("id").GetString());

        var (secondLogin, secondBody) = await LoginAsync(first.CustomerId, "bea", "other-secret");
        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);
        Assert.Equal(secondOperatorId.ToString("D"), CorePushHttp.Data(secondBody).GetProperty("operator_id").GetString());
        Assert.Equal(first.ProviderId, CorePushHttp.Data(secondBody).GetProperty("id").GetString());

        for (int attempt = 0; attempt < AuthLockoutDefaults.MaxFailedAttempts; attempt++)
        {
            var (failed, _) = await LoginAsync(first.CustomerId, AuthTestSeed.Username, "wrong");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var (lockedFirst, lockedBody) = await LoginAsync(first.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        Assert.Equal(HttpStatusCode.Unauthorized, lockedFirst.StatusCode);
        Assert.Contains(AuthErrorCodes.AccountLocked, CorePushHttp.ErrorCodes(lockedBody));

        var (secondStillWorks, _) = await LoginAsync(first.CustomerId, "bea", "other-secret");
        Assert.Equal(HttpStatusCode.OK, secondStillWorks.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorA = await verifyDb.Operators.SingleAsync(item => item.Id == first.OperatorId);
        Operator operatorB = await verifyDb.Operators.SingleAsync(item => item.Id == secondOperatorId);
        Assert.True(operatorA.FailedLoginAttempts >= AuthLockoutDefaults.MaxFailedAttempts);
        Assert.NotNull(operatorA.LockedUntil);
        Assert.Equal(0, operatorB.FailedLoginAttempts);
        Assert.Null(operatorB.LockedUntil);
        Assert.False(operatorA.IsLocked);
        Assert.False(operatorB.IsLocked);

        AuthAuditLog lockAudit = await verifyDb.AuthAuditLogs
            .Where(item =>
                item.CustomerId == first.CustomerId &&
                item.EventType == nameof(AuthAuditEventType.AccountLocked))
            .OrderByDescending(item => item.OccurredAt)
            .FirstAsync();
        Assert.Equal(first.OperatorId, lockAudit.OperatorId);
        Assert.Equal(first.ProviderId, lockAudit.ProviderId);
    }

    [Fact]
    public async Task Login_Success_ResetsFailedLoginCounterWithoutChangingCoreLock()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        await MutateOperatorAsync(user.OperatorId, item =>
        {
            item.FailedLoginAttempts = 3;
            item.IsLocked = false;
        });

        var (response, _) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, AuthTestSeed.Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        Assert.Equal(0, operatorAccount.FailedLoginAttempts);
        Assert.Null(operatorAccount.LockedUntil);
        Assert.NotNull(operatorAccount.LastSuccessfulLoginAt);
        Assert.False(operatorAccount.IsLocked);
        Assert.True(operatorAccount.IsActive);
        Assert.True(operatorAccount.IsAccountEnabled);
    }

    [Fact]
    public async Task Login_FailedAttempts_DoNotOverwriteCoreSecurityFields()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DateTimeOffset expiresAt = DateTimeOffset.UtcNow.AddDays(10);
        await MutateOperatorAsync(user.OperatorId, item =>
        {
            item.HasExpiry = true;
            item.ExpiresAt = expiresAt;
            item.IsLocked = false;
            item.IsActive = true;
            item.IsAccountEnabled = true;
        });

        var (response, _) = await LoginAsync(user.CustomerId, AuthTestSeed.Username, "wrong");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        Assert.Equal(1, operatorAccount.FailedLoginAttempts);
        Assert.False(operatorAccount.IsLocked);
        Assert.True(operatorAccount.IsActive);
        Assert.True(operatorAccount.IsAccountEnabled);
        Assert.True(operatorAccount.HasExpiry);
        Assert.Equal(expiresAt, operatorAccount.ExpiresAt);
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

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> LoginAsync(
        Guid customerId,
        string username,
        string password)
    {
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, customerId);
        var deviceSession = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory,
            customerId,
            pairing.DeviceId);

        return await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "username": "{{username}}",
              "password": "{{password}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: deviceSession.AccessToken);
    }
}
