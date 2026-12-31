using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class AuthServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DeviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid RegistrationId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid DeviceSessionId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid OperatorId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

    private readonly IProviderPasswordProtector _passwordProtector = new ProviderPasswordProtector();

    [Fact]
    public async Task LoginAsync_ReturnsProviderSessionForValidCredentials()
    {
        AuthProviderRecord provider = CreateProvider();
        AuthService service = CreateService(provider);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("provider-1", response.Data!.Id);
        Assert.Equal(OperatorId.ToString("D"), response.Data.OperatorId);
        Assert.Equal("Ada Lovelace", response.Data.FullName);
        Assert.Equal("ada@example.com", response.Data.Email);
        Assert.Null(response.Data.CurrencySymbol);
        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(response.Data.ProviderSessionToken));
        Assert.NotNull(response.Data.ProviderSessionExpiresAt);
        Assert.NotNull(response.Data.ProviderSessionAbsoluteExpiresAt);
    }

    [Fact]
    public async Task LoginAsync_RejectsCallerWithoutDeviceSession()
    {
        AuthService service = CreateService(CreateProvider());
        ClaimsPrincipal anonymous = new(new ClaimsIdentity());

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            anonymous,
            ValidLogin(),
            CancellationToken.None);

        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.DeviceSessionRequired, response.Errors![0].Code);
    }

    [Fact]
    public async Task LoginAsync_RejectsMismatchedCustomer()
    {
        AuthService service = CreateService(CreateProvider());

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(customerId: Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")),
            ValidLogin(),
            CancellationToken.None);

        Assert.Equal(403, response.StatusCode);
        Assert.Equal(AuthErrorCodes.DeviceSessionMismatch, response.Errors![0].Code);
    }

    [Fact]
    public async Task LoginAsync_RejectsUnpairedDevice()
    {
        AuthService service = CreateService(CreateProvider(), devicePaired: false);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.DeviceNotPaired, response.Errors![0].Code);
    }

    [Fact]
    public async Task LoginAsync_ReturnsDefaultCurrencySymbolWhenConfigured()
    {
        AuthProviderRecord provider = CreateProvider();
        AuthService service = CreateService(provider, currencySymbol: "USD");

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal("USD", response.Data!.CurrencySymbol);
    }

    [Fact]
    public async Task LoginAsync_ReturnsInvalidCredentialsForWrongPassword()
    {
        AuthService service = CreateService(CreateProvider());

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(password: "wrong"),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.InvalidCredentials, response.Errors![0].Code);
    }

    [Fact]
    public async Task LoginAsync_ReturnsAccountLockedWhenProviderIsLocked()
    {
        AuthProviderRecord provider = CreateProvider();
        AuthOperatorRecord operatorAccount = CreateOperator(
            isLocked: false,
            lockedUntil: DateTimeOffset.UtcNow.AddMinutes(10));
        AuthService service = CreateService(provider, operatorAccount: operatorAccount);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.AccountLocked, response.Errors![0].Code);
    }

    [Fact]
    public async Task LoginAsync_FailedSessionIssuance_DoesNotRecordSuccessfulLogin()
    {
        AuthProviderRecord provider = CreateProvider();
        FakeAuthOperatorRepository operators = new(CreateOperator());
        RecordingAuthAuditService audit = new();
        AuthService service = CreateService(
            provider,
            operatorRepository: operators,
            sessionService: new FakeOperatorSessionService(issueSession: false),
            audit: audit);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.SessionRevoked, response.Errors![0].Code);
        Assert.Null(operators.LastSuccessfulLoginAt);
        Assert.DoesNotContain(audit.Events, item => item.EventType == AuthAuditEventType.LoginSucceeded);
        AuthAuditEvent failed = Assert.Single(audit.Events, item => item.EventType == AuthAuditEventType.LoginFailed);
        Assert.Equal(OperatorId, failed.OperatorId);
        Assert.Equal("provider-1", failed.ProviderId);
    }

    [Fact]
    public async Task LoginAsync_Success_AuditsOperatorAndProviderSeparately()
    {
        AuthProviderRecord provider = CreateProvider();
        RecordingAuthAuditService audit = new();
        AuthService service = CreateService(provider, audit: audit);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.True(response.Success);
        AuthAuditEvent succeeded = Assert.Single(audit.Events, item => item.EventType == AuthAuditEventType.LoginSucceeded);
        Assert.Equal(OperatorId, succeeded.OperatorId);
        Assert.Equal("provider-1", succeeded.ProviderId);
    }

    [Fact]
    public async Task LoginAsync_UnresolvedUsername_LeavesOperatorAuditAttributionNull()
    {
        AuthProviderRecord provider = CreateProvider();
        RecordingAuthAuditService audit = new();
        AuthService service = CreateService(provider, audit: audit);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            new LoginRequest
            {
                CustomerId = CustomerId.ToString(),
                Username = "missing",
                Password = "secret",
                DeviceId = DeviceId.ToString()
            },
            CancellationToken.None);

        Assert.False(response.Success);
        AuthAuditEvent failed = Assert.Single(audit.Events, item => item.EventType == AuthAuditEventType.LoginFailed);
        Assert.Null(failed.OperatorId);
        Assert.Null(failed.ProviderId);
    }

    [Fact]
    public async Task RefreshAsync_ReturnsNewSessionForValidOpaqueToken()
    {
        AuthService service = CreateService(CreateProvider(), refreshStatus: SessionRefreshStatus.Rotated);
        string rawRefresh = RefreshTokenGenerator.GenerateOpaqueToken();

        ServiceResponse<RefreshResponse> response = await service.RefreshAsync(
            new RefreshRequest { RefreshToken = rawRefresh },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal("rotated-refresh-token", response.Data!.RefreshToken);
        Assert.Equal("rotated-access-token", response.Data.AccessToken);
        Assert.Null(response.Data.User);
    }

    [Fact]
    public async Task RefreshAsync_ReturnsReuseDetectedCodeWhenTokenAlreadyConsumed()
    {
        AuthService service = CreateService(CreateProvider(), refreshStatus: SessionRefreshStatus.ReuseDetected);

        ServiceResponse<RefreshResponse> response = await service.RefreshAsync(
            new RefreshRequest { RefreshToken = RefreshTokenGenerator.GenerateOpaqueToken() },
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.RefreshTokenReuseDetected, response.Errors![0].Code);
    }

    [Fact]
    public async Task RefreshAsync_ReturnsInvalidRefreshTokenWhenRotationFails()
    {
        AuthService service = CreateService(CreateProvider(), refreshStatus: SessionRefreshStatus.Invalid);

        ServiceResponse<RefreshResponse> response = await service.RefreshAsync(
            new RefreshRequest { RefreshToken = "expired" },
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.InvalidRefreshToken, response.Errors![0].Code);
    }

    [Fact]
    public async Task LogoutAsync_SucceedsEvenWhenTokenIsMissing()
    {
        AuthService service = CreateService(CreateProvider());

        ServiceResponse<object?> response = await service.LogoutAsync(
            new LogoutRequest { RefreshToken = null },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(204, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ReturnsMappedProfileFromOperatorAuthContext()
    {
        AuthContextAccessor accessor = new()
        {
            Operator = new OperatorAuthContext(
                Guid.NewGuid(),
                OperatorId,
                "provider-1",
                CustomerId,
                RegistrationId,
                DeviceId,
                DateTimeOffset.UtcNow.AddDays(7),
                DateTimeOffset.UtcNow.AddDays(30))
        };

        AuthService service = CreateService(CreateProvider(), authContext: accessor);

        ServiceResponse<AuthUserResponse> response = await service.GetCurrentUserAsync(
            new ClaimsPrincipal(new ClaimsIdentity()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal("provider-1", response.Data!.Id);
        Assert.Equal(OperatorId.ToString("D"), response.Data.OperatorId);
        Assert.Equal("Ada Lovelace", response.Data.FullName);
        Assert.Equal("ada@example.com", response.Data.Email);
        Assert.Null(response.Data.ProviderSessionToken);
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithoutOperatorAuthContext_Returns401()
    {
        AuthService service = CreateService(CreateProvider());

        ServiceResponse<AuthUserResponse> response = await service.GetCurrentUserAsync(
            DevicePrincipal(),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.ProviderSessionRequired, response.Errors![0].Code);
    }

    private AuthOperatorRecord CreateOperator(
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null,
        bool isActive = true,
        bool isAccountEnabled = true,
        bool providerUnlinked = false) =>
        new()
        {
            Id = OperatorId,
            CustomerId = CustomerId,
            CoreId = "op-1",
            Username = "ada",
            Password = _passwordProtector.NormalizeCoreSha256Hex(
                _passwordProtector.ComputeCoreSha256Hex("secret")),
            DisplayName = "Ada",
            ProviderId = providerUnlinked ? null : "provider-1",
            RoleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            IsActive = isActive,
            IsAccountEnabled = isAccountEnabled,
            IsLocked = isLocked,
            HasExpiry = false,
            FailedLoginAttempts = lockedUntil is null ? 0 : 5,
            LockedUntil = lockedUntil,
            IsProviderUnlinkedOrIneligible = providerUnlinked
        };

    private AuthProviderRecord CreateProvider(
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null) =>
        new()
        {
            Id = "provider-1",
            CustomerId = CustomerId,
            PersonId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Username = "ada",
            Password = _passwordProtector.NormalizeCoreSha256Hex(
                _passwordProtector.ComputeCoreSha256Hex("secret")),
            Color = 42,
            LoginAttempts = 0,
            IsLocked = isLocked,
            LockedUntil = lockedUntil,
            FirstName = "Ada",
            LastName = "Lovelace",
            EmailAddress = "ada@example.com"
        };

    private static ClaimsPrincipal DevicePrincipal(Guid? customerId = null, Guid? deviceId = null) =>
        new(new ClaimsIdentity(
        [
            new Claim(SecurityClaimTypes.TokenKind, AuthTokenKinds.Device),
            new Claim(SecurityClaimTypes.SessionId, DeviceSessionId.ToString("D")),
            new Claim(SecurityClaimTypes.RegistrationId, RegistrationId.ToString("D")),
            new Claim(SecurityClaimTypes.ProductId, "dentrooper360"),
            new Claim(SecurityClaimTypes.CustomerId, (customerId ?? CustomerId).ToString("D")),
            new Claim(SecurityClaimTypes.DeviceId, (deviceId ?? DeviceId).ToString("D"))
        ], authenticationType: "test"));

    private static LoginRequest ValidLogin(string password = "secret") =>
        new()
        {
            CustomerId = CustomerId.ToString(),
            Username = "ada",
            Password = password,
            DeviceId = DeviceId.ToString()
        };

    private AuthService CreateService(
        AuthProviderRecord provider,
        SessionRefreshStatus refreshStatus = SessionRefreshStatus.Rotated,
        string? currencySymbol = null,
        FakeAuthProviderRepository? repository = null,
        bool devicePaired = true,
        IAuthContextAccessor? authContext = null,
        AuthOperatorRecord? operatorAccount = null,
        FakeAuthOperatorRepository? operatorRepository = null,
        FakeOperatorSessionService? sessionService = null,
        IAuthAuditService? audit = null) =>
        new(
            operatorRepository ?? new FakeAuthOperatorRepository(operatorAccount ?? CreateOperator()),
            repository ?? new FakeAuthProviderRepository(provider),
            new FakeProviderClinicMembershipRepository(provider),
            new FakeCustomerDefaultCurrencyRepository(currencySymbol),
            new FakeDevicePairingRepository(devicePaired),
            _passwordProtector,
            new FakeSessionRefreshTokenService(refreshStatus),
            sessionService ?? new FakeOperatorSessionService(),
            authContext ?? new AuthContextAccessor(),
            audit ?? new NoOpAuthAuditService(),
            TimeProvider.System);

    private sealed class FakeCustomerDefaultCurrencyRepository(string? currencySymbol)
        : ICustomerDefaultCurrencyRepository
    {
        public Task<string?> GetDefaultCurrencySymbolAsync(
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(currencySymbol);
    }

    private sealed class FakeDevicePairingRepository(bool isPaired) : IDevicePairingRepository
    {
        public Task<DevicePairingRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult<DevicePairingRecord?>(isPaired && id == RegistrationId
                ? CreatePairing(CustomerId, DeviceId)
                : null);

        public Task<IReadOnlyList<DevicePairingRecord>> ListByDeviceIdAsync(
            Guid deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DevicePairingRecord>>([]);

        public Task<DevicePairingRecord?> GetByDeviceAndCustomerAsync(
            Guid deviceId,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult<DevicePairingRecord?>(isPaired
                ? CreatePairing(customerId, deviceId)
                : null);

        public Task<int> CountSuccessfulByCustomerAsync(
            Guid customerId,
            Guid? excludeDeviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(0);

        public Task<int> CountSuccessfulCustomersByDeviceAsync(
            Guid deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(0);

        public Task<DevicePairingRecord> RecordFailureAsync(
            DevicePairingRecord pairing,
            DateTimeOffset failedAt,
            CancellationToken cancellationToken) =>
            Task.FromResult(pairing);

        public Task<DevicePairingRecord> UpsertSuccessAsync(
            DevicePairingRecord pairing,
            DateTimeOffset succeededAt,
            CancellationToken cancellationToken) =>
            Task.FromResult(pairing);

        public Task<bool> RemoveByDeviceAndCustomerAsync(
            Guid deviceId,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        private static DevicePairingRecord CreatePairing(Guid customerId, Guid deviceId) =>
            new()
            {
                Id = RegistrationId,
                CustomerId = customerId,
                ProductId = "dentrooper360",
                DeviceId = deviceId,
                DeviceName = "Clinic Tablet",
                Platform = "android",
                Version = "1.0.0",
                ApiKeyHash = "hash",
                PairedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
    }

    private sealed class FakeProviderClinicMembershipRepository(AuthProviderRecord provider)
        : IProviderClinicMembershipRepository
    {
        public Task<IReadOnlyList<ProviderClinicMembershipRecord>> ListForProviderAsync(
            Guid customerId,
            string providerId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProviderClinicMembershipRecord>>(
            [
                new ProviderClinicMembershipRecord
                {
                    Id = Guid.Empty,
                    AccountId = Guid.Empty,
                    CustomerId = provider.CustomerId,
                    ProviderId = provider.Id,
                    ClinicDisplayName = null,
                    SyncScope = provider.SyncScope,
                    ScopeVersion = provider.ScopeVersion,
                    IsActive = true
                }
            ]);

        public Task<ProviderClinicMembershipRecord?> GetForProviderAsync(
            Guid customerId,
            string providerId,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProviderClinicMembershipRecord?>(null);
    }

    private sealed class FakeAuthOperatorRepository(AuthOperatorRecord operatorAccount) : IAuthOperatorRepository
    {
        private AuthOperatorRecord _operator = operatorAccount;

        public Task<AuthOperatorLookupResult> FindByCustomerAndUsernameAsync(
            Guid customerId,
            string username,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                customerId == _operator.CustomerId &&
                username.Equals(_operator.Username, StringComparison.OrdinalIgnoreCase)
                    ? AuthOperatorLookupResult.Found(_operator)
                    : AuthOperatorLookupResult.Missing);

        public Task<AuthOperatorRecord?> GetByIdAsync(
            Guid customerId,
            Guid operatorId,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthOperatorRecord?>(
                customerId == _operator.CustomerId && operatorId == _operator.Id
                    ? _operator
                    : null);

        public Task<AuthOperatorRecord?> GetEligibilityByIdAsync(
            Guid customerId,
            Guid operatorId,
            CancellationToken cancellationToken) =>
            GetByIdAsync(customerId, operatorId, cancellationToken);

        public Task<AuthOperatorRecord?> RecordLoginFailureAsync(
            Guid customerId,
            Guid operatorId,
            DateTimeOffset failedAt,
            CancellationToken cancellationToken)
        {
            if (customerId != _operator.CustomerId || operatorId != _operator.Id)
                return Task.FromResult<AuthOperatorRecord?>(null);

            int attempts = _operator.FailedLoginAttempts;
            DateTimeOffset? lockedUntil = _operator.LockedUntil;
            if (lockedUntil is { } expired && expired <= failedAt)
            {
                attempts = 0;
                lockedUntil = null;
            }

            attempts++;
            if (attempts >= AuthLockoutDefaults.MaxFailedAttempts)
                lockedUntil = failedAt.Add(AuthLockoutDefaults.LockoutDuration);

            _operator = new AuthOperatorRecord
            {
                Id = _operator.Id,
                CustomerId = _operator.CustomerId,
                CoreId = _operator.CoreId,
                Username = _operator.Username,
                Password = _operator.Password,
                DisplayName = _operator.DisplayName,
                ProviderId = _operator.ProviderId,
                RoleId = _operator.RoleId,
                IsActive = _operator.IsActive,
                IsAccountEnabled = _operator.IsAccountEnabled,
                IsLocked = _operator.IsLocked,
                HasExpiry = _operator.HasExpiry,
                ExpiresAt = _operator.ExpiresAt,
                FailedLoginAttempts = attempts,
                LockedUntil = lockedUntil,
                LastSuccessfulLoginAt = _operator.LastSuccessfulLoginAt,
                IsProviderUnlinkedOrIneligible = _operator.IsProviderUnlinkedOrIneligible
            };
            return Task.FromResult<AuthOperatorRecord?>(_operator);
        }

        public Task<bool> RecordLoginSuccessAsync(
            Guid customerId,
            Guid operatorId,
            DateTimeOffset succeededAt,
            CancellationToken cancellationToken)
        {
            if (customerId != _operator.CustomerId || operatorId != _operator.Id)
                return Task.FromResult(false);

            if (!_operator.IsActive ||
                !_operator.IsAccountEnabled ||
                _operator.IsLocked ||
                string.IsNullOrWhiteSpace(_operator.ProviderId) ||
                _operator.IsProviderUnlinkedOrIneligible ||
                (_operator.LockedUntil is { } lockedUntil && lockedUntil > succeededAt) ||
                (_operator.HasExpiry && (_operator.ExpiresAt is null || _operator.ExpiresAt <= succeededAt)))
            {
                return Task.FromResult(false);
            }

            _operator = new AuthOperatorRecord
            {
                Id = _operator.Id,
                CustomerId = _operator.CustomerId,
                CoreId = _operator.CoreId,
                Username = _operator.Username,
                Password = _operator.Password,
                DisplayName = _operator.DisplayName,
                ProviderId = _operator.ProviderId,
                RoleId = _operator.RoleId,
                IsActive = _operator.IsActive,
                IsAccountEnabled = _operator.IsAccountEnabled,
                IsLocked = _operator.IsLocked,
                HasExpiry = _operator.HasExpiry,
                ExpiresAt = _operator.ExpiresAt,
                FailedLoginAttempts = 0,
                LockedUntil = null,
                LastSuccessfulLoginAt = succeededAt,
                IsProviderUnlinkedOrIneligible = _operator.IsProviderUnlinkedOrIneligible
            };
            return Task.FromResult(true);
        }

        public DateTimeOffset? LastSuccessfulLoginAt => _operator.LastSuccessfulLoginAt;
    }

    private sealed class FakeAuthProviderRepository(AuthProviderRecord provider) : IAuthProviderRepository
    {
        public Task<AuthProviderRecord?> GetByUsernameAsync(
            Guid customerId,
            string username,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthProviderRecord?>(
                customerId == provider.CustomerId &&
                username.Equals(provider.Username, StringComparison.OrdinalIgnoreCase)
                    ? provider
                    : null);

        public Task<AuthProviderRecord?> GetByIdAsync(
            Guid customerId,
            string providerId,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthProviderRecord?>(
                customerId == provider.CustomerId && providerId == provider.Id
                    ? provider
                    : null);

        public Task UpdateLoginSuccessAsync(
            Guid customerId,
            string providerId,
            DateTimeOffset succeededAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task UpdateLoginFailureAsync(
            Guid customerId,
            string providerId,
            DateTimeOffset failedAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class FakeSessionRefreshTokenService(SessionRefreshStatus status)
        : ISessionRefreshTokenService
    {
        public Task<CoreSessionTokens> IssueCoreSessionAsync(
            Guid customerId,
            string productId,
            string? installationId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<DeviceSessionTokens> IssueDeviceSessionAsync(
            Guid registrationId,
            Guid customerId,
            string productId,
            Guid deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new DeviceSessionTokens
            {
                AccessToken = "device-access-token",
                RefreshToken = RefreshTokenGenerator.GenerateOpaqueToken(),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10),
                RefreshExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CustomerId = customerId.ToString("D"),
                ProductId = productId,
                DeviceId = deviceId.ToString("D"),
                SessionId = Guid.NewGuid(),
                RegistrationId = registrationId
            });

        public Task<SessionRefreshInspection> RotateAsync(
            string rawRefreshToken,
            CancellationToken cancellationToken,
            Guid? expectedDeviceId = null) =>
            Task.FromResult(new SessionRefreshInspection
            {
                Status = status,
                Identity = new SessionRefreshIdentity
                {
                    TokenId = Guid.NewGuid(),
                    SessionId = DeviceSessionId,
                    TokenKind = AuthTokenKinds.DeviceRefresh,
                    CustomerId = CustomerId,
                    ProductId = "dentrooper360",
                    RegistrationId = RegistrationId,
                    DeviceId = DeviceId,
                    SessionExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
                },
                AccessToken = status == SessionRefreshStatus.Rotated ? "rotated-access-token" : null,
                AccessExpiresAt = status == SessionRefreshStatus.Rotated
                    ? DateTimeOffset.UtcNow.AddMinutes(10)
                    : null,
                RefreshToken = status == SessionRefreshStatus.Rotated ? "rotated-refresh-token" : null,
                RefreshExpiresAt = status == SessionRefreshStatus.Rotated
                    ? DateTimeOffset.UtcNow.AddDays(30)
                    : null
            });

        public Task<SessionRefreshIdentity?> RevokeByRefreshTokenAsync(
            string rawRefreshToken,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult<SessionRefreshIdentity?>(null);

        public Task<bool> RevokeSessionFamilyAsync(
            Guid sessionId,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    private sealed class RecordingAuthAuditService : IAuthAuditService
    {
        public List<AuthAuditEvent> Events { get; } = [];

        public Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken)
        {
            Events.Add(auditEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeOperatorSessionService(bool issueSession = true) : IOperatorSessionService
    {
        public Task<IssuedOperatorSession?> IssueAsync(
            string providerId,
            Guid customerId,
            Guid devicePairingId,
            Guid deviceId,
            Guid deviceSessionId,
            Guid operatorId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IssuedOperatorSession?>(issueSession
                ? new IssuedOperatorSession
                {
                    SessionId = Guid.NewGuid(),
                    RawToken = RefreshTokenGenerator.GenerateOpaqueToken(),
                    ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
                    AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
                }
                : null);

        public Task<IssuedOperatorSession?> IssueAndCompleteLoginAsync(
            string providerId,
            Guid customerId,
            Guid devicePairingId,
            Guid deviceId,
            Guid deviceSessionId,
            Guid operatorId,
            string expectedPasswordHash,
            CancellationToken cancellationToken) =>
            IssueAsync(
                providerId,
                customerId,
                devicePairingId,
                deviceId,
                deviceSessionId,
                operatorId,
                cancellationToken);

        public Task<int> RevokeByOperatorAndCustomerAsync(
            Guid operatorId,
            Guid customerId,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(0);

        public Task<OperatorSessionValidationResult> ValidateAndTouchAsync(
            string? rawCredential,
            DeviceAuthContext deviceContext,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<OperatorSessionRecord?> RevokeByCredentialAsync(
            string? rawCredential,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult<OperatorSessionRecord?>(null);

        public Task<bool> RevokeByIdAsync(
            Guid sessionId,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<int> RevokeByRegistrationAsync(
            Guid devicePairingId,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(0);

        public Task<int> RevokeByProviderAndCustomerAsync(
            string providerId,
            Guid customerId,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(0);
    }
}
