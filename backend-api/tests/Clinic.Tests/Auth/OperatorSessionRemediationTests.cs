using System.Data.Common;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Auth;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Auth;

/// <summary>
/// P1-03 remediation: tenant FKs, monotonic activity, issuance/revocation
/// consistency and final expiry checks on SQLite.
/// </summary>
public sealed class OperatorSessionRemediationTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();

    public OperatorSessionRemediationTests()
    {
        _ = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task UnpairedDeviceRegistration_CanPersistWithNullCustomerId()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Guid registrationId = Guid.NewGuid();
        DateTimeOffset now = _factory.Clock.GetUtcNow();
        db.DevicePairings.Add(new DevicePairing
        {
            Id = registrationId,
            CustomerId = null,
            ProductId = "dentrooper360",
            DeviceId = Guid.NewGuid(),
            DeviceName = "Unpaired Tablet",
            Platform = "android",
            Version = "1.0.0",
            ApiKeyHash = new string('a', 64),
            UpdatedAt = now
        });

        await db.SaveChangesAsync();

        DevicePairing stored = await db.DevicePairings.SingleAsync(item => item.Id == registrationId);
        Assert.Null(stored.CustomerId);
    }

    [Fact]
    public async Task UnpairedRegistration_CanBeClaimedThenPersistAnOperatorSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        Guid registrationId = Guid.NewGuid();
        DateTimeOffset now = _factory.Clock.GetUtcNow();

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.DevicePairings.Add(new DevicePairing
        {
            Id = registrationId,
            CustomerId = null,
            ProductId = "dentrooper360",
            DeviceId = deviceId,
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0",
            ApiKeyHash = new string('b', 64),
            UpdatedAt = now
        });
        await db.SaveChangesAsync();

        DevicePairingRepository pairings = new(db);
        await pairings.UpsertSuccessAsync(
            new DevicePairingRecord
            {
                Id = registrationId,
                CustomerId = user.CustomerId,
                ProductId = "dentrooper360",
                DeviceId = deviceId,
                DeviceName = "Clinic Tablet",
                Platform = "android",
                Version = "1.0.0",
                ApiKeyHash = new string('c', 64)
            },
            now,
            CancellationToken.None);

        DevicePairing claimed = await db.DevicePairings.AsNoTracking().SingleAsync(item => item.Id == registrationId);
        Assert.Equal(user.CustomerId, claimed.CustomerId);

        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            user.CustomerId,
            deviceId: deviceId);
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        IssuedOperatorSession? issued = await sessions.IssueAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            deviceId,
            device.SessionId,
            user.OperatorId,
            CancellationToken.None);

        Assert.NotNull(issued);
        Assert.Equal(registrationId, device.RegistrationId);
        OperatorSession session = await db.OperatorSessions.AsNoTracking().SingleAsync(item => item.Id == issued.SessionId);
        Assert.Equal(registrationId, session.DevicePairingId);
        Assert.Equal(user.CustomerId, session.CustomerId);
        Assert.Equal(deviceId, session.DeviceId);
    }

    [Fact]
    public async Task MatchingTenantProviderAndPairing_CanPersistAnOperatorSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        OperatorSession session = await db.OperatorSessions.SingleAsync(item => item.Id == issued.SessionId);
        DevicePairing pairing = await db.DevicePairings.SingleAsync(item => item.Id == device.RegistrationId);

        Assert.Equal(user.CustomerId, session.CustomerId);
        Assert.Equal(user.ProviderId, session.ProviderId);
        Assert.Equal(pairing.CustomerId, session.CustomerId);
        Assert.Equal(pairing.DeviceId, session.DeviceId);
    }

    [Fact]
    public async Task CrossTenantProviderRelationship_CannotBePersisted()
    {
        AuthTestUser local = AuthTestSeed.SeedProvider(_factory.Services, username: "local-op");
        AuthTestUser foreign = AuthTestSeed.SeedProvider(_factory.Services, username: "foreign-op");
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, local.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.OperatorSessions.Add(CreateSession(
            local,
            device,
            providerId: foreign.ProviderId,
            customerId: local.CustomerId,
            deviceId: Guid.Parse(device.DeviceId)));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task CrossTenantPairingRelationship_CannotBePersisted()
    {
        AuthTestUser local = AuthTestSeed.SeedProvider(_factory.Services, username: "local-pair");
        AuthTestUser foreign = AuthTestSeed.SeedProvider(_factory.Services, username: "foreign-pair");
        DeviceSessionTokens localDevice = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            local.CustomerId);
        DeviceSessionTokens foreignDevice = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            foreign.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.OperatorSessions.Add(CreateSession(
            local,
            localDevice,
            providerId: local.ProviderId,
            customerId: local.CustomerId,
            deviceId: Guid.Parse(localDevice.DeviceId),
            pairingId: foreignDevice.RegistrationId));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task MismatchedDevicePairingRelationship_CannotBePersisted()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.OperatorSessions.Add(CreateSession(
            user,
            device,
            providerId: user.ProviderId,
            customerId: user.CustomerId,
            deviceId: Guid.NewGuid()));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task PairingRemoval_StillCascadesOperatorSessions()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DevicePairing pairing = await db.DevicePairings.SingleAsync(item => item.Id == device.RegistrationId);
        db.DevicePairings.Remove(pairing);
        await db.SaveChangesAsync();

        Assert.False(await db.OperatorSessions.AnyAsync(item => item.Id == issued.SessionId));
    }

    [Fact]
    public async Task OutOfOrderActivityUpdate_DoesNotMoveLastActivityOrSlidingExpiryBackwards()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (_, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        await using ClinicDbContext db = CreateContext();
        OperatorSessionRepository repository = new(db);
        DateTimeOffset later = _factory.Clock.GetUtcNow().AddHours(2);
        DateTimeOffset earlier = later.AddHours(-1);

        OperatorSessionRecord? first = await repository.TouchActivityAsync(
            issued.SessionId,
            later,
            later.AddDays(7),
            CancellationToken.None);
        Assert.NotNull(first);

        OperatorSessionRecord? second = await repository.TouchActivityAsync(
            issued.SessionId,
            earlier,
            earlier.AddDays(7),
            CancellationToken.None);
        Assert.NotNull(second);
        Assert.Equal(first.LastActivityAt, second.LastActivityAt);
        Assert.Equal(first.ExpiresAt, second.ExpiresAt);
        Assert.True(second.ExpiresAt <= second.AbsoluteExpiresAt);
    }

    [Fact]
    public async Task ActivityUpdate_DoesNotReviveExpiredOrRevokedSessions()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (_, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        await using ClinicDbContext db = CreateContext();
        OperatorSession stored = await db.OperatorSessions.SingleAsync(item => item.Id == issued.SessionId);
        DateTimeOffset expiredAt = stored.ExpiresAt.AddMinutes(1);
        OperatorSessionRepository repository = new(db);

        OperatorSessionRecord? expiredTouch = await repository.TouchActivityAsync(
            issued.SessionId,
            expiredAt,
            expiredAt.AddDays(7),
            CancellationToken.None);
        Assert.Null(expiredTouch);

        stored = await db.OperatorSessions.AsNoTracking().SingleAsync(item => item.Id == issued.SessionId);
        Assert.True(stored.ExpiresAt < expiredAt);

        await repository.RevokeByIdAsync(issued.SessionId, _factory.Clock.GetUtcNow(), "logout", CancellationToken.None);
        OperatorSessionRecord? revokedTouch = await repository.TouchActivityAsync(
            issued.SessionId,
            _factory.Clock.GetUtcNow(),
            _factory.Clock.GetUtcNow().AddDays(7),
            CancellationToken.None);
        Assert.Null(revokedTouch);
    }

    [Fact]
    public async Task SlidingExpiry_NeverExceedsAbsoluteExpiry()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (_, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        await using ClinicDbContext db = CreateContext();
        OperatorSession stored = await db.OperatorSessions.SingleAsync(item => item.Id == issued.SessionId);
        OperatorSessionRepository repository = new(db);
        DateTimeOffset now = stored.ExpiresAt.AddSeconds(-1);

        OperatorSessionRecord? touched = await repository.TouchActivityAsync(
            issued.SessionId,
            now,
            stored.AbsoluteExpiresAt.AddDays(5),
            CancellationToken.None);

        Assert.NotNull(touched);
        Assert.Equal(stored.AbsoluteExpiresAt, touched.ExpiresAt);
        Assert.True(touched.ExpiresAt <= touched.AbsoluteExpiresAt);
    }

    [Fact]
    public async Task FinalValidation_RejectsASessionThatExpiresDuringTheRequest()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        ClockAdvanceInterceptor interceptor = new(_factory.Clock, TimeSpan.FromDays(8));
        await using ClinicDbContext db = CreateContext(interceptor);
        OperatorSessionService service = new(
            new OperatorSessionRepository(db),
            new AuthOperatorRepository(db),
            Options.Create(CreateJwtOptions()),
            _factory.Clock);

        OperatorSessionValidationResult result = await service.ValidateAndTouchAsync(
            issued.RawToken,
            DeviceContext(device, user.CustomerId),
            CancellationToken.None);

        Assert.Equal(OperatorSessionValidationStatus.Expired, result.Status);
        Assert.Null(result.Context);
    }

    [Fact]
    public async Task OrderedOperatorDisableThenIssuance_DoesNotCreateASession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        operatorAccount.IsActive = false;
        await db.SaveChangesAsync();
        await sessions.RevokeByOperatorAndCustomerAsync(
            user.OperatorId,
            user.CustomerId,
            "operator_ineligible",
            CancellationToken.None);

        IssuedOperatorSession? issued = await sessions.IssueAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            CancellationToken.None);

        Assert.Null(issued);
        Assert.False(await db.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId && item.RevokedAt == null));
    }

    [Fact]
    public async Task OrderedIssuanceThenOperatorRevocation_RevokesTheIssuedSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        int revoked = await sessions.RevokeByOperatorAndCustomerAsync(
            user.OperatorId,
            user.CustomerId,
            "operator_ineligible",
            CancellationToken.None);
        Assert.Equal(1, revoked);

        OperatorSessionValidationResult validation = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            DeviceContext(device, user.CustomerId),
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Revoked, validation.Status);
        Assert.Null(validation.Context);
    }

    [Fact]
    public async Task OrderedProviderDeactivationThenIssuance_DoesNotCreateASession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        Provider provider = await db.Providers.SingleAsync(item => item.Id == user.ProviderId);
        provider.DeletedAt = _factory.Clock.GetUtcNow();
        await db.SaveChangesAsync();
        await sessions.RevokeByProviderAndCustomerAsync(
            user.ProviderId,
            user.CustomerId,
            "provider_deactivated",
            CancellationToken.None);

        IssuedOperatorSession? issued = await sessions.IssueAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            CancellationToken.None);

        Assert.Null(issued);
        Assert.False(await db.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId && item.RevokedAt == null));
    }

    [Fact]
    public async Task OrderedIssuanceThenProviderRevocation_RevokesTheIssuedSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        int revoked = await sessions.RevokeByProviderAndCustomerAsync(
            user.ProviderId,
            user.CustomerId,
            "provider_deactivated",
            CancellationToken.None);
        Assert.Equal(1, revoked);

        OperatorSessionValidationResult validation = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            DeviceContext(device, user.CustomerId),
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Revoked, validation.Status);
    }

    [Fact]
    public async Task OrderedRegistrationRevocationThenIssuance_DoesNotCreateASession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        await sessions.RevokeByRegistrationAsync(device.RegistrationId, "logout", CancellationToken.None);

        DeviceSession storedDevice = await db.DeviceSessions.SingleAsync(item => item.Id == device.SessionId);
        storedDevice.RevokedAt = _factory.Clock.GetUtcNow();
        storedDevice.RevocationReason = "logout";
        await db.SaveChangesAsync();

        IssuedOperatorSession? issued = await sessions.IssueAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            CancellationToken.None);
        Assert.Null(issued);
    }

    [Fact]
    public async Task OrderedIssuanceThenRegistrationRevocation_RevokesTheIssuedSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        int revoked = await sessions.RevokeByRegistrationAsync(
            device.RegistrationId,
            "logout",
            CancellationToken.None);
        Assert.True(revoked >= 1);

        OperatorSessionValidationResult validation = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            DeviceContext(device, user.CustomerId),
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Revoked, validation.Status);
    }

    [Fact]
    public async Task ConcurrentIssuanceAndOperatorRevocation_DoesNotLeaveAnActiveSessionForARevokedOperator()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using (IServiceScope disableScope = _factory.Services.CreateScope())
        {
            ClinicDbContext disableDb = disableScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Operator operatorAccount = await disableDb.Operators.SingleAsync(item => item.Id == user.OperatorId);
            operatorAccount.IsActive = false;
            await disableDb.SaveChangesAsync();
        }

        using IServiceScope issueScope = _factory.Services.CreateScope();
        using IServiceScope revokeScope = _factory.Services.CreateScope();
        IOperatorSessionService issuer = issueScope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        IOperatorSessionService revoker = revokeScope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = issueScope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        Task<IssuedOperatorSession?> issue = issuer.IssueAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            CancellationToken.None);
        Task<int> revoke = revoker.RevokeByOperatorAndCustomerAsync(
            user.OperatorId,
            user.CustomerId,
            "operator_ineligible",
            CancellationToken.None);
        await Task.WhenAll(issue, revoke);

        IssuedOperatorSession? issued = await issue;
        if (issued is not null)
        {
            OperatorSession stored = await db.OperatorSessions.AsNoTracking()
                .SingleAsync(item => item.Id == issued.SessionId);
            Assert.NotNull(stored.RevokedAt);
        }

        Assert.False(await db.OperatorSessions.AsNoTracking()
            .AnyAsync(item => item.CustomerId == user.CustomerId && item.RevokedAt == null));
    }

    private ClinicDbContext CreateContext(params IInterceptor[] interceptors)
    {
        DbContextOptionsBuilder<ClinicDbContext> builder = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlite(_factory.ConnectionString);
        if (interceptors.Length > 0)
            builder.AddInterceptors(interceptors);
        return new ClinicDbContext(builder.Options);
    }

    private static DeviceAuthContext DeviceContext(DeviceSessionTokens device, Guid customerId) =>
        new(
            device.SessionId,
            device.RegistrationId,
            customerId,
            "dentrooper360",
            Guid.Parse(device.DeviceId),
            device.ExpiresAt);

    private OperatorSession CreateSession(
        AuthTestUser user,
        DeviceSessionTokens device,
        string providerId,
        Guid customerId,
        Guid deviceId,
        Guid? pairingId = null)
    {
        DateTimeOffset now = _factory.Clock.GetUtcNow();
        return new OperatorSession
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            OperatorId = user.OperatorId,
            ProviderId = providerId,
            DevicePairingId = pairingId ?? device.RegistrationId,
            DeviceId = deviceId,
            CredentialHash = Convert.ToHexString(Guid.NewGuid().ToByteArray()) + Convert.ToHexString(Guid.NewGuid().ToByteArray()),
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now.AddDays(7),
            AbsoluteExpiresAt = now.AddDays(30)
        };
    }

    private static JwtOptions CreateJwtOptions() =>
        new()
        {
            Issuer = "test",
            CoreAudience = "core",
            DeviceAudience = "device",
            CoreSigningKey = "test-core-signing-key-at-least-32-bytes!!",
            DeviceSigningKey = "test-device-signing-key-at-least-32bytes",
            ProviderSessionInactivityDays = 7,
            ProviderSessionAbsoluteLifetimeDays = 30
        };

    private sealed class ClockAdvanceInterceptor(ManualTimeProvider clock, TimeSpan advance) : DbCommandInterceptor
    {
        private bool _advanced;

        public override int NonQueryExecuted(
            DbCommand command,
            CommandExecutedEventData eventData,
            int result)
        {
            AdvanceIfActivityUpdate(command);
            return base.NonQueryExecuted(command, eventData, result);
        }

        public override ValueTask<int> NonQueryExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            AdvanceIfActivityUpdate(command);
            return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
        }

        private void AdvanceIfActivityUpdate(DbCommand command)
        {
            if (_advanced)
                return;
            if (!command.CommandText.Contains("operator_sessions", StringComparison.OrdinalIgnoreCase))
                return;
            if (!command.CommandText.Contains("last_activity_at", StringComparison.OrdinalIgnoreCase))
                return;

            clock.Advance(advance);
            _advanced = true;
        }
    }
}
