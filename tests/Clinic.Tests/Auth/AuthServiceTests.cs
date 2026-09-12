using System.Security.Claims;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Security;
using Clinic.Application.Auth.Services;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class AuthServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly Sha256PasswordHasher _hasher = new();

    [Fact]
    public async Task LoginAsync_ReturnsSessionForValidCredentials()
    {
        AuthProviderRecord provider = CreateProvider();
        AuthService service = CreateService(provider);

        ServiceResponse<LoginResponse> response = await service.LoginAsync(
            new LoginRequest
            {
                CustomerId = CustomerId.ToString(),
                Username = "ada",
                Password = "secret"
            },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("access-token", response.Data!.AccessToken);
        Assert.Equal("refresh-token", response.Data.RefreshToken);
        Assert.Equal("Ada Lovelace", response.Data.User.FullName);
        Assert.Equal("ada@example.com", response.Data.User.Email);
        Assert.Null(response.Data.User.CurrencySymbol);
    }

    [Fact]
    public async Task LoginAsync_ReturnsDefaultCurrencySymbolWhenConfigured()
    {
        AuthProviderRecord provider = CreateProvider();
        AuthService service = CreateService(provider, currencySymbol: "USD");

        ServiceResponse<LoginResponse> response = await service.LoginAsync(
            new LoginRequest
            {
                CustomerId = CustomerId.ToString(),
                Username = "ada",
                Password = "secret"
            },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal("USD", response.Data!.User.CurrencySymbol);
    }

    [Fact]
    public async Task LoginAsync_ReturnsInvalidCredentialsForWrongPassword()
    {
        AuthService service = CreateService(CreateProvider());

        ServiceResponse<LoginResponse> response = await service.LoginAsync(
            new LoginRequest
            {
                CustomerId = CustomerId.ToString(),
                Username = "ada",
                Password = "wrong"
            },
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

        ServiceResponse<LoginResponse> response = await service.LoginAsync(
            new LoginRequest
            {
                CustomerId = CustomerId.ToString(),
                Username = "ada",
                Password = "secret"
            },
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
            Password = _hasher.Hash("secret"),
            Color = 42,
            LoginAttempts = 0,
            IsLocked = isLocked,
            LockedUntil = lockedUntil,
            FirstName = "Ada",
            LastName = "Lovelace",
            EmailAddress = "ada@example.com"
        };

    private AuthService CreateService(
        AuthProviderRecord provider,
        bool rotateSuccessfully = true,
        string? currencySymbol = null) =>
        new(
            new FakeAuthProviderRepository(provider),
            new FakeProviderClinicMembershipRepository(provider),
            new FakeCustomerDefaultCurrencyRepository(currencySymbol),
            _hasher,
            new FakeJwtTokenService(),
            new FakeRefreshTokenService(provider, rotateSuccessfully));

    private sealed class FakeCustomerDefaultCurrencyRepository(string? currencySymbol)
        : ICustomerDefaultCurrencyRepository
    {
        public Task<string?> GetDefaultCurrencySymbolAsync(
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(currencySymbol);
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
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public AccessTokenResult GenerateAccessToken(AuthProviderRecord provider, DateTimeOffset issuedAt) =>
            new()
            {
                Token = "access-token",
                ExpiresAt = issuedAt.AddMinutes(15)
            };
    }

    private sealed class FakeRefreshTokenService(AuthProviderRecord provider, bool rotateSuccessfully) : IRefreshTokenService
    {
        public Task<IssuedRefreshToken> IssueAsync(
            string providerId,
            Guid customerId,
            DateTimeOffset issuedAt,
            CancellationToken cancellationToken) =>
            Task.FromResult(new IssuedRefreshToken
            {
                TokenId = Guid.NewGuid(),
                ProviderId = providerId,
                CustomerId = customerId,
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
    }
}
