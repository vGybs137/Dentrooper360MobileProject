using System.Data.Common;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Options;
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
using Xunit.Abstractions;

namespace Clinic.Tests.Auth;

/// <summary>
/// Relational operator-session issuance, validation, revocation, cancellation,
/// persistence-failure and query-count coverage on SQLite.
/// </summary>
public sealed class OperatorSessionRelationalTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();
    private readonly ITestOutputHelper _output;

    public OperatorSessionRelationalTests(ITestOutputHelper output)
    {
        _output = output;
        _ = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task IssueAndCompleteLogin_RecordsSuccessOnlyWhenTheSessionIsInserted()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);

        IssuedOperatorSession? issued = await sessions.IssueAndCompleteLoginAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            operatorAccount.Password,
            CancellationToken.None);

        Assert.NotNull(issued);
        Operator updated = await db.Operators.AsNoTracking().SingleAsync(item => item.Id == user.OperatorId);
        Assert.NotNull(updated.LastSuccessfulLoginAt);
        Assert.Equal(0, updated.FailedLoginAttempts);
        Assert.True(await db.OperatorSessions.AnyAsync(item => item.Id == issued.SessionId && item.OperatorId == user.OperatorId));
    }

    [Fact]
    public async Task IssueAndCompleteLogin_WrongPasswordHash_DoesNotInsertASessionOrRecordSuccess()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        IssuedOperatorSession? issued = await sessions.IssueAndCompleteLoginAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            "stale-hash",
            CancellationToken.None);

        Assert.Null(issued);
        Assert.False(await db.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId));
        Operator operatorAccount = await db.Operators.AsNoTracking().SingleAsync(item => item.Id == user.OperatorId);
        Assert.Null(operatorAccount.LastSuccessfulLoginAt);
    }

    [Fact]
    public async Task IssueAndCompleteLogin_PasswordChangedBeforeIssuance_DoesNotInsertASessionOrRecordSuccess()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        string verifiedHash = operatorAccount.Password;
        operatorAccount.Password = "changed-hash";
        await db.SaveChangesAsync();

        IssuedOperatorSession? issued = await sessions.IssueAndCompleteLoginAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            verifiedHash,
            CancellationToken.None);

        Assert.Null(issued);
        Assert.False(await db.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId));
        Operator unchanged = await db.Operators.AsNoTracking().SingleAsync(item => item.Id == user.OperatorId);
        Assert.Null(unchanged.LastSuccessfulLoginAt);
        Assert.Equal("changed-hash", unchanged.Password);
    }

    [Fact]
    public async Task IssueAndCompleteLogin_CancelledToken_DoesNotLeaveAUsableSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);
        using CancellationTokenSource cts = new();
        cts.Cancel();

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sessions.IssueAndCompleteLoginAsync(
                user.ProviderId,
                user.CustomerId,
                device.RegistrationId,
                Guid.Parse(device.DeviceId),
                device.SessionId,
                user.OperatorId,
                operatorAccount.Password,
                cts.Token));

        Assert.False(await db.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId && item.RevokedAt == null));
        Operator unchanged = await db.Operators.AsNoTracking().SingleAsync(item => item.Id == user.OperatorId);
        Assert.Null(unchanged.LastSuccessfulLoginAt);
    }

    [Fact]
    public async Task IssueAndCompleteLogin_PersistenceFailure_DoesNotRecordSuccessOrLeaveASession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);
        ToggleableSaveChangesFailureInterceptor interceptor = new();
        interceptor.ArmSingleFailure();

        await using ClinicDbContext db = CreateContext(interceptor);
        OperatorSessionRepository sessions = new(db);
        AuthOperatorRepository operators = new(db);
        OperatorSessionService service = new(
            sessions,
            operators,
            Options.Create(CreateJwtOptions()),
            _factory.Clock);

        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.IssueAndCompleteLoginAsync(
                user.ProviderId,
                user.CustomerId,
                device.RegistrationId,
                Guid.Parse(device.DeviceId),
                device.SessionId,
                user.OperatorId,
                operatorAccount.Password,
                CancellationToken.None));

        await using ClinicDbContext verify = CreateContext();
        Assert.False(await verify.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId));
        Operator unchanged = await verify.Operators.SingleAsync(item => item.Id == user.OperatorId);
        Assert.Null(unchanged.LastSuccessfulLoginAt);
    }

    [Fact]
    public async Task OperatorSpecificRevocation_DoesNotRevokeAnotherOperatorSharingTheProvider()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId;
        using (IServiceScope seed = _factory.Services.CreateScope())
        {
            ClinicDbContext db = seed.ServiceProvider.GetRequiredService<ClinicDbContext>();
            secondOperatorId = AuthTestSeed.SeedLinkedOperator(
                db,
                first.CustomerId,
                first.ProviderId,
                "bea",
                password: await PasswordHashAsync(db, first.OperatorId),
                now: _factory.Clock.GetUtcNow(),
                coreId: "op-bea");
            await db.SaveChangesAsync();
        }

        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, first.CustomerId);
        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext verifyDb = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        string password = await PasswordHashAsync(verifyDb, first.OperatorId);

        IssuedOperatorSession? firstSession = await sessions.IssueAndCompleteLoginAsync(
            first.ProviderId,
            first.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            first.OperatorId,
            password,
            CancellationToken.None);
        IssuedOperatorSession? secondSession = await sessions.IssueAndCompleteLoginAsync(
            first.ProviderId,
            first.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            secondOperatorId,
            password,
            CancellationToken.None);
        Assert.NotNull(firstSession);
        Assert.NotNull(secondSession);

        int revoked = await sessions.RevokeByOperatorAndCustomerAsync(
            first.OperatorId,
            first.CustomerId,
            "operator_logout",
            CancellationToken.None);
        Assert.Equal(1, revoked);

        OperatorSession firstStored = await verifyDb.OperatorSessions.AsNoTracking()
            .SingleAsync(item => item.Id == firstSession.SessionId);
        OperatorSession secondStored = await verifyDb.OperatorSessions.AsNoTracking()
            .SingleAsync(item => item.Id == secondSession.SessionId);
        Assert.NotNull(firstStored.RevokedAt);
        Assert.Null(secondStored.RevokedAt);

        int providerWide = await sessions.RevokeByProviderAndCustomerAsync(
            first.ProviderId,
            first.CustomerId,
            "provider_deactivated",
            CancellationToken.None);
        Assert.Equal(1, providerWide);
        Assert.NotNull((await verifyDb.OperatorSessions.AsNoTracking()
            .SingleAsync(item => item.Id == secondSession.SessionId)).RevokedAt);
    }

    [Fact]
    public async Task ConcurrentValidationAndRevocation_DoesNotAuthorizeARevokedSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);
        DeviceAuthContext deviceContext = new(
            device.SessionId,
            device.RegistrationId,
            user.CustomerId,
            "dentrooper360",
            Guid.Parse(device.DeviceId),
            device.ExpiresAt);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();

        Task<OperatorSessionValidationResult> validate = sessions.ValidateAndTouchAsync(
            issued.RawToken,
            deviceContext,
            CancellationToken.None);
        Task<OperatorSessionRecord?> revoke = sessions.RevokeByCredentialAsync(
            issued.RawToken,
            "logout",
            CancellationToken.None);
        await Task.WhenAll(validate, revoke);

        OperatorSessionValidationResult concurrent = await validate;
        if (concurrent.Status != OperatorSessionValidationStatus.Valid)
            Assert.Null(concurrent.Context);

        OperatorSessionValidationResult after = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            deviceContext,
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Revoked, after.Status);
        Assert.Null(after.Context);
    }

    [Fact]
    public async Task OrderedRevocationThenValidation_DoesNotAuthorizeTheRevokedSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);
        DeviceAuthContext deviceContext = new(
            device.SessionId,
            device.RegistrationId,
            user.CustomerId,
            "dentrooper360",
            Guid.Parse(device.DeviceId),
            device.ExpiresAt);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();

        OperatorSessionRecord? revoked = await sessions.RevokeByCredentialAsync(
            issued.RawToken,
            "logout",
            CancellationToken.None);
        Assert.NotNull(revoked);

        OperatorSessionValidationResult validation = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            deviceContext,
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Revoked, validation.Status);
        Assert.Null(validation.Context);
    }

    [Fact]
    public async Task OrderedValidationThenRevocation_AllowsTheCompletedValidationThenRejectsLaterRequests()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);
        DeviceAuthContext deviceContext = new(
            device.SessionId,
            device.RegistrationId,
            user.CustomerId,
            "dentrooper360",
            Guid.Parse(device.DeviceId),
            device.ExpiresAt);

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();

        OperatorSessionValidationResult validation = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            deviceContext,
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Valid, validation.Status);
        Assert.Equal(user.OperatorId, validation.OperatorId);

        OperatorSessionRecord? revoked = await sessions.RevokeByCredentialAsync(
            issued.RawToken,
            "logout",
            CancellationToken.None);
        Assert.NotNull(revoked);

        OperatorSessionValidationResult after = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            deviceContext,
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.Revoked, after.Status);
        Assert.Null(after.Context);
    }

    [Fact]
    public async Task ValidateAndTouch_QueryCount_DoesNotIncludeASeparateProviderLookupInTheSessionService()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        CommandCountingInterceptor interceptor = new();
        await using ClinicDbContext db = CreateContext(interceptor);
        OperatorSessionService service = new(
            new OperatorSessionRepository(db),
            new AuthOperatorRepository(db),
            Options.Create(CreateJwtOptions()),
            _factory.Clock);

        interceptor.Reset();
        OperatorSessionValidationResult result = await service.ValidateAndTouchAsync(
            issued.RawToken,
            new DeviceAuthContext(
                device.SessionId,
                device.RegistrationId,
                user.CustomerId,
                "dentrooper360",
                Guid.Parse(device.DeviceId),
                device.ExpiresAt),
            CancellationToken.None);

        Assert.Equal(OperatorSessionValidationStatus.Valid, result.Status);
        Assert.Equal(user.OperatorId, result.OperatorId);
        Assert.Equal(user.ProviderId, result.ProviderId);
        _output.WriteLine($"ValidateAndTouchAsync SQLite command count: {interceptor.Total}");
        foreach (string commandText in interceptor.CommandTexts)
            _output.WriteLine(commandText);

        Assert.Equal(6, interceptor.Total);
        Assert.True(interceptor.Total < 10, "REV-303 requires fewer than the P1-03 baseline of 10 commands.");
        Assert.Contains(
            interceptor.CommandTexts,
            sql => sql.Contains("operator_sessions", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            interceptor.CommandTexts,
            sql => sql.Contains("\"password\"", StringComparison.OrdinalIgnoreCase) ||
                   sql.Contains("[password]", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task OrderedLoginSuccessThenLockout_KeepsTheIssuedSessionUntilValidationSeesTheLock()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (device, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IAuthOperatorRepository operators = scope.ServiceProvider.GetRequiredService<IAuthOperatorRepository>();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        DateTimeOffset now = _factory.Clock.GetUtcNow();

        for (int attempt = 0; attempt < AuthLockoutDefaults.MaxFailedAttempts; attempt++)
        {
            await operators.RecordLoginFailureAsync(
                user.CustomerId,
                user.OperatorId,
                now,
                CancellationToken.None);
        }

        OperatorSessionValidationResult validation = await sessions.ValidateAndTouchAsync(
            issued.RawToken,
            new DeviceAuthContext(
                device.SessionId,
                device.RegistrationId,
                user.CustomerId,
                "dentrooper360",
                Guid.Parse(device.DeviceId),
                device.ExpiresAt),
            CancellationToken.None);
        Assert.Equal(OperatorSessionValidationStatus.OperatorLocked, validation.Status);
        Assert.Equal(user.OperatorId, validation.OperatorId);
    }

    [Fact]
    public async Task OrderedLockoutThenLoginIssuance_DoesNotCreateASession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, user.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        IAuthOperatorRepository operators = scope.ServiceProvider.GetRequiredService<IAuthOperatorRepository>();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DateTimeOffset now = _factory.Clock.GetUtcNow();

        for (int attempt = 0; attempt < AuthLockoutDefaults.MaxFailedAttempts; attempt++)
        {
            await operators.RecordLoginFailureAsync(
                user.CustomerId,
                user.OperatorId,
                now,
                CancellationToken.None);
        }

        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        IssuedOperatorSession? issued = await sessions.IssueAndCompleteLoginAsync(
            user.ProviderId,
            user.CustomerId,
            device.RegistrationId,
            Guid.Parse(device.DeviceId),
            device.SessionId,
            user.OperatorId,
            operatorAccount.Password,
            CancellationToken.None);
        Assert.Null(issued);
        Assert.False(await db.OperatorSessions.AnyAsync(item => item.CustomerId == user.CustomerId));
        Assert.Null(operatorAccount.LastSuccessfulLoginAt);
    }

    private ClinicDbContext CreateContext(params IInterceptor[] interceptors)
    {
        DbContextOptionsBuilder<ClinicDbContext> builder = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlite(_factory.ConnectionString);
        if (interceptors.Length > 0)
            builder.AddInterceptors(interceptors);
        return new ClinicDbContext(builder.Options);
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

    private static async Task<string> PasswordHashAsync(ClinicDbContext db, Guid operatorId) =>
        (await db.Operators.SingleAsync(item => item.Id == operatorId)).Password;

    private sealed class CommandCountingInterceptor : DbCommandInterceptor
    {
        public int Total { get; private set; }

        public List<string> CommandTexts { get; } = [];

        public void Reset()
        {
            Total = 0;
            CommandTexts.Clear();
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Count(command);
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Count(command);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result)
        {
            Count(command);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Count(command);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<object> ScalarExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result)
        {
            Count(command);
            return base.ScalarExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result,
            CancellationToken cancellationToken = default)
        {
            Count(command);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }

        private void Count(DbCommand command)
        {
            Total++;
            CommandTexts.Add(command.CommandText);
        }
    }
}
