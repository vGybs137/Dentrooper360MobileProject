using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Security;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Auth.Services;

public sealed class AuthService(
    IAuthProviderRepository providers,
    ICustomerDefaultCurrencyRepository customerDefaultCurrencies,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokens,
    IRefreshTokenService refreshTokens) : IAuthService
{
    private readonly IAuthProviderRepository _providers = providers;
    private readonly ICustomerDefaultCurrencyRepository _customerDefaultCurrencies = customerDefaultCurrencies;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IJwtTokenService _jwtTokens = jwtTokens;
    private readonly IRefreshTokenService _refreshTokens = refreshTokens;

    public async Task<ServiceResponse<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId) ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return InvalidCredentials<LoginResponse>();
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid customerId = Guid.Parse(request.CustomerId!);
        AuthProviderRecord? provider = await _providers.GetByUsernameAsync(
            customerId,
            request.Username,
            cancellationToken);

        if (provider is null)
            return InvalidCredentials<LoginResponse>();

        if (IsCurrentlyLocked(provider, now))
            return AccountLocked<LoginResponse>();

        if (!_passwordHasher.Verify(request.Password, provider.Password))
        {
            await _providers.UpdateLoginFailureAsync(provider.Id, now, cancellationToken);
            return WillLockAfterFailure(provider, now)
                ? AccountLocked<LoginResponse>()
                : InvalidCredentials<LoginResponse>();
        }

        await _providers.UpdateLoginSuccessAsync(provider.Id, now, cancellationToken);
        return ServiceResponse.Success(await CreateLoginResponseAsync(provider, now, cancellationToken), 200);
    }

    public async Task<ServiceResponse<RefreshResponse>> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return InvalidRefreshToken<RefreshResponse>();

        DateTimeOffset now = DateTimeOffset.UtcNow;
        IssuedRefreshToken? rotated = await _refreshTokens.ValidateAndRotateAsync(
            request.RefreshToken,
            now,
            cancellationToken);

        if (rotated is null)
            return InvalidRefreshToken<RefreshResponse>();

        AuthProviderRecord? provider = await _providers.GetByIdAsync(
            rotated.CustomerId,
            rotated.ProviderId,
            cancellationToken);

        if (provider is null)
            return InvalidRefreshToken<RefreshResponse>();

        AccessTokenResult accessToken = _jwtTokens.GenerateAccessToken(provider, now);

        return ServiceResponse.Success(
            new RefreshResponse
            {
                AccessToken = accessToken.Token,
                RefreshToken = rotated.RawToken,
                ExpiresAt = accessToken.ExpiresAt,
                User = await MapUserAsync(provider, cancellationToken)
            },
            200);
    }

    public async Task<ServiceResponse<object?>> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await _refreshTokens.RevokeAsync(
                request.RefreshToken,
                DateTimeOffset.UtcNow,
                cancellationToken);
        }

        return ServiceResponse.Success<object?>(null, 204);
    }

    public async Task<ServiceResponse<AuthUserResponse>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        string? providerId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        string? customerIdValue = principal.FindFirst(AuthClaimTypes.CustomerId)?.Value;

        if (string.IsNullOrWhiteSpace(providerId) || !GuidValidator.BeValidNonEmptyGuid(customerIdValue))
        {
            return Fail<AuthUserResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be resolved.",
                401);
        }

        AuthProviderRecord? provider = await _providers.GetByIdAsync(
            Guid.Parse(customerIdValue!),
            providerId,
            cancellationToken);

        if (provider is null)
        {
            return Fail<AuthUserResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be found.",
                404);
        }

        return ServiceResponse.Success(await MapUserAsync(provider, cancellationToken), 200);
    }

    private async Task<LoginResponse> CreateLoginResponseAsync(
        AuthProviderRecord provider,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        AccessTokenResult accessToken = _jwtTokens.GenerateAccessToken(provider, now);
        IssuedRefreshToken refreshToken = await _refreshTokens.IssueAsync(
            provider.Id,
            provider.CustomerId,
            now,
            cancellationToken);

        return new LoginResponse
        {
            AccessToken = accessToken.Token,
            RefreshToken = refreshToken.RawToken,
            ExpiresAt = accessToken.ExpiresAt,
            User = await MapUserAsync(provider, cancellationToken)
        };
    }

    private async Task<AuthUserResponse> MapUserAsync(
        AuthProviderRecord provider,
        CancellationToken cancellationToken)
    {
        string? currencySymbol = await _customerDefaultCurrencies.GetDefaultCurrencySymbolAsync(
            provider.CustomerId,
            cancellationToken);

        return AuthUserMapper.Map(provider, currencySymbol);
    }

    private static bool IsCurrentlyLocked(AuthProviderRecord provider, DateTimeOffset now) =>
        provider.IsLocked && (provider.LockedUntil is null || provider.LockedUntil > now);

    private static bool WillLockAfterFailure(AuthProviderRecord provider, DateTimeOffset now)
    {
        int attempts = provider.LoginAttempts;
        if (provider.IsLocked && provider.LockedUntil is { } lockedUntil && lockedUntil <= now)
            attempts = 0;

        return attempts + 1 >= AuthLockoutDefaults.MaxFailedAttempts;
    }

    private static ServiceResponse<T> InvalidCredentials<T>() =>
        Fail<T>(AuthErrorCodes.InvalidCredentials, "Invalid username or password.", 401);

    private static ServiceResponse<T> AccountLocked<T>() =>
        Fail<T>(AuthErrorCodes.AccountLocked, "The account is locked.", 401);

    private static ServiceResponse<T> InvalidRefreshToken<T>() =>
        Fail<T>(AuthErrorCodes.InvalidRefreshToken, "The refresh token is invalid or expired.", 401);

    private static ServiceResponse<T> Fail<T>(string code, string message, int statusCode) =>
        ServiceResponse.Fail<T>(
            [new ResponseError { Code = code, Message = message }],
            statusCode);
}
