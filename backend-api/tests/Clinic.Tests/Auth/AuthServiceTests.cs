using System.Security.Claims;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Crypto;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class AuthServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DeviceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private readonly IProviderPasswordProtector _passwordProtector = new ProviderPasswordProtector();

    [Fact]
    public async Task LoginAsync_ReturnsSessionForValidCredentials()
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
        Assert.Equal("Ada Lovelace", response.Data.FullName);
        Assert.Equal("ada@example.com", response.Data.Email);
        Assert.Null(response.Data.CurrencySymbol);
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
        AuthProviderRecord provider = CreateProvider(
            isLocked: true,
            lockedUntil: DateTimeOffset.UtcNow.AddMinutes(10));
        AuthService service = CreateService(provider);

        ServiceResponse<AuthUserResponse> response = await service.LoginAsync(
            DevicePrincipal(),
            ValidLogin(),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.AccountLocked, response.Errors![0].Code);
    }

    [Fact]
    public async Task RefreshAsync_ReturnsNewSessionForValidToken()
    {
        AuthService service = CreateService(CreateProvider());

        ServiceResponse<RefreshResponse> response = await service.RefreshAsync(
            new RefreshRequest { RefreshToken = "valid-refresh" },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal("rotated-refresh", response.Data!.RefreshToken);
        Assert.Equal("access-token", response.Data.AccessToken);
    }

    [Fact]
    public async Task RefreshAsync_ReturnsInvalidRefreshTokenWhenRotationFails()
    {
        AuthService service = CreateService(CreateProvider(), rotateSuccessfully: false);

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
    public async Task GetCurrentUserAsync_ReturnsMappedProfile()
    {
        AuthService service = CreateService(CreateProvider());
        ClaimsPrincipal principal = new(new ClaimsIdentity(
        [
            new Claim("sub", "provider-1"),
            new Claim(SecurityClaimTypes.CustomerId, CustomerId.ToString())
        ], "test"));

        ServiceResponse<AuthUserResponse> response = await service.GetCurrentUserAsync(
            principal,
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal("provider-1", response.Data!.Id);
        Assert.Equal("Ada Lovelace", response.Data.FullName);
        Assert.Equal("ada@example.com", response.Data.Email);
    }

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
            new Claim(SecurityClaimTypes.CustomerId, (customerId ?? CustomerId).ToString()),
            new Claim(SecurityClaimTypes.DeviceId, (deviceId ?? DeviceId).ToString())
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
        bool rotateSuccessfully = true,
        string? currencySymbol = null,
        FakeAuthProviderRepository? repository = null,
        bool devicePaired = true) =>
        new(
            repository ?? new FakeAuthProviderRepository(provider),
            new FakeProviderClinicMembershipRepository(provider),
            new FakeCustomerDefaultCurrencyRepository(currencySymbol),
            new FakeDevicePairingRepository(devicePaired),
            _passwordProtector,
            new FakeJwtTokenService(),
            new FakeRefreshTokenService(provider, rotateSuccessfully),
            new NoOpSessionRefreshTokenService(),
            new NoOpAuthAuditService());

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
        public Task<IReadOnlyList<DevicePairingRecord>> ListByDeviceIdAsync(
            Guid deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DevicePairingRecord>>([]);

        public Task<DevicePairingRecord?> GetByDeviceAndCustomerAsync(
            Guid deviceId,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult<DevicePairingRecord?>(isPaired
                ? new DevicePairingRecord
                {
                    CustomerId = customerId,
                    ProductId = "dentrooper360",
                    DeviceId = deviceId,
                    DeviceName = "Clinic Tablet",
                    Platform = "android",
                    Version = "1.0.0",
                    ApiKeyHash = "hash",
                    PairedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
                : null);

        public Task<DevicePairingRecord?> GetByApiKeyHashAsync(
            string apiKeyHash,
            CancellationToken cancellationToken) =>
            Task.FromResult<DevicePairingRecord?>(null);

        public Task<DevicePairingRecord?> GetByRegistrationKeyHashAsync(
            string registrationKeyHash,
            CancellationToken cancellationToken) =>
            Task.FromResult<DevicePairingRecord?>(null);

        public Task<DevicePairingRecord?> GetByApiKeyHashAndCustomerAsync(
            string apiKeyHash,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult<DevicePairingRecord?>(null);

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
            Task.FromResult<ProviderClinicMembershipRecord?>(
                customerId == provider.CustomerId && providerId == provider.Id
                    ? new ProviderClinicMembershipRecord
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
                    : null);
    }

    private sealed class FakeAuthProviderRepository(AuthProviderRecord provider) : IAuthProviderRepository
    {
        public string? UpdatedPasswordHash { get; private set; }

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
            string providerId,
            DateTimeOffset succeededAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task UpdateLoginFailureAsync(
            string providerId,
            DateTimeOffset failedAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task UpdatePasswordHashAsync(
            string providerId,
            string passwordHash,
            CancellationToken cancellationToken)
        {
            UpdatedPasswordHash = passwordHash;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public AccessTokenResult GenerateAccessToken(
            AuthProviderRecord provider,
            DateTimeOffset issuedAt,
            AccessTokenContext? context = null) =>
            new()
            {
                Token = "access-token",
                ExpiresAt = issuedAt.AddMinutes(10)
            };

        public CoreSessionTokens GenerateCoreSession(
            Guid customerId,
            string productId,
            DateTimeOffset issuedAt,
            Guid? sessionId = null) =>
            new()
            {
                AccessToken = "core-access-token",
                RefreshToken = "core-refresh-token",
                ExpiresAt = issuedAt.AddMinutes(10),
                CustomerId = customerId.ToString("D"),
                ProductId = productId,
                SessionId = sessionId ?? Guid.NewGuid()
            };

        public SessionRefreshIdentity? TryReadCoreRefresh(string refreshToken) => null;

        public DeviceSessionTokens GenerateDeviceSession(
            Guid customerId,
            string productId,
            Guid deviceId,
            DateTimeOffset issuedAt,
            Guid? sessionId = null) =>
            new()
            {
                AccessToken = "device-access-token",
                RefreshToken = "device-refresh-token",
                ExpiresAt = issuedAt.AddMinutes(10),
                CustomerId = customerId.ToString("D"),
                ProductId = productId,
                DeviceId = deviceId.ToString("D"),
                SessionId = sessionId ?? Guid.NewGuid()
            };

        public SessionRefreshIdentity? TryReadDeviceRefresh(string refreshToken) => null;
    }

    private sealed class FakeRefreshTokenService(AuthProviderRecord provider, bool rotateSuccessfully) : IRefreshTokenService
    {
        public Task<IssuedRefreshToken> IssueAsync(
            string providerId,
            Guid customerId,
            DateTimeOffset issuedAt,
            CancellationToken cancellationToken,
            Guid? familyId = null,
            string? deviceId = null) =>
            Task.FromResult(new IssuedRefreshToken
            {
                TokenId = Guid.NewGuid(),
                FamilyId = familyId ?? Guid.NewGuid(),
                ProviderId = providerId,
                CustomerId = customerId,
                DeviceId = deviceId,
                RawToken = "refresh-token",
                ExpiresAt = issuedAt.AddDays(7)
            });

        public Task<IssuedRefreshToken?> ValidateAndRotateAsync(
            string rawToken,
            DateTimeOffset now,
            CancellationToken cancellationToken) =>
            Task.FromResult<IssuedRefreshToken?>(
                rotateSuccessfully
                    ? new IssuedRefreshToken
                    {
                        TokenId = Guid.NewGuid(),
                        FamilyId = Guid.NewGuid(),
                        ProviderId = provider.Id,
                        CustomerId = provider.CustomerId,
                        RawToken = "rotated-refresh",
                        ExpiresAt = now.AddDays(7)
                    }
                    : null);

        public Task RevokeAsync(
            string rawToken,
            DateTimeOffset revokedAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task RevokeFamilyByRawTokenAsync(
            string rawToken,
            DateTimeOffset revokedAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
