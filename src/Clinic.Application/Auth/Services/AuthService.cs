using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Helpers;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Auth.Services;

public sealed class AuthService(
    IAuthProviderRepository providers,
    IProviderClinicMembershipRepository memberships,
    ICustomerDefaultCurrencyRepository customerDefaultCurrencies,
    IDevicePairingRepository devicePairings,
    IProviderPasswordProtector passwordProtector,
    IJwtTokenService jwtTokens,
    IRefreshTokenService refreshTokens) : IAuthService
{
    private readonly IAuthProviderRepository _providers = providers;
    private readonly IProviderClinicMembershipRepository _memberships = memberships;
    private readonly ICustomerDefaultCurrencyRepository _customerDefaultCurrencies = customerDefaultCurrencies;
    private readonly IDevicePairingRepository _devicePairings = devicePairings;
    private readonly IProviderPasswordProtector _passwordProtector = passwordProtector;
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
        string? deviceId = NormalizeDeviceId(request.DeviceId);

        if (deviceId is not null)
        {
            ServiceResponse<LoginResponse>? pairingFailure =
                await EnsureDevicePairedAsync<LoginResponse>(deviceId, customerId, now, cancellationToken);
            if (pairingFailure is not null)
                return pairingFailure;
        }

        AuthProviderRecord? provider = await _providers.GetByUsernameAsync(
            customerId,
            request.Username,
            cancellationToken);

        if (provider is null)
            return InvalidCredentials<LoginResponse>();

        if (IsCurrentlyLocked(provider, now))
            return AccountLocked<LoginResponse>();

        if (!_passwordProtector.VerifyPlaintext(request.Password, provider.Password))
        {
            await _providers.UpdateLoginFailureAsync(provider.Id, now, cancellationToken);
            return WillLockAfterFailure(provider, now)
                ? AccountLocked<LoginResponse>()
                : InvalidCredentials<LoginResponse>();
        }

        await _providers.UpdateLoginSuccessAsync(provider.Id, now, cancellationToken);
        return ServiceResponse.Success(
            await CreateLoginResponseAsync(provider, now, deviceId, cancellationToken),
            200);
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

        string? deviceId = NormalizeDeviceId(request.DeviceId) ?? rotated.DeviceId;
        if (deviceId is not null)
        {
            ServiceResponse<RefreshResponse>? pairingFailure =
                await EnsureDevicePairedAsync<RefreshResponse>(
                    deviceId,
                    rotated.CustomerId,
                    now,
                    cancellationToken);
            if (pairingFailure is not null)
                return pairingFailure;
        }

        AuthProviderRecord? provider = await _providers.GetByIdAsync(
            rotated.CustomerId,
            rotated.ProviderId,
            cancellationToken);

        if (provider is null)
            return InvalidRefreshToken<RefreshResponse>();

        AccessTokenResult accessToken = _jwtTokens.GenerateAccessToken(
            provider,
            now,
            new AccessTokenContext
            {
                DeviceId = deviceId,
                SessionId = rotated.FamilyId
            });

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
        if (!TryResolveIdentity(principal, out Guid customerId, out string providerId))
        {
            return Fail<AuthUserResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be resolved.",
                401);
        }

        AuthProviderRecord? provider = await _providers.GetByIdAsync(
            customerId,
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

    public async Task<ServiceResponse<ClinicsResponse>> ListClinicsAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        if (!TryResolveIdentity(principal, out Guid customerId, out string providerId))
        {
            return Fail<ClinicsResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be resolved.",
                401);
        }

        AuthProviderRecord? provider = await _providers.GetByIdAsync(
            customerId,
            providerId,
            cancellationToken);

        if (provider is null)
        {
            return Fail<ClinicsResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be found.",
                404);
        }

        IReadOnlyList<ProviderClinicMembershipRecord> memberships =
            await _memberships.ListForProviderAsync(customerId, providerId, cancellationToken);

        return ServiceResponse.Success(
            new ClinicsResponse
            {
                ActiveCustomerId = customerId.ToString(),
                Clinics = memberships.Select(MapMembership).ToList()
            },
            200);
    }

    public async Task<ServiceResponse<SwitchClinicResponse>> SwitchClinicAsync(
        ClaimsPrincipal principal,
        SwitchClinicRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveIdentity(principal, out Guid activeCustomerId, out string activeProviderId))
        {
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be resolved.",
                401);
        }

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId))
        {
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicSwitchForbidden,
                "customer_id must be a valid non-empty GUID.",
                422);
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid targetCustomerId = Guid.Parse(request.CustomerId!);
        string? deviceId = NormalizeDeviceId(request.DeviceId)
            ?? principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value;

        if (deviceId is not null)
        {
            ServiceResponse<SwitchClinicResponse>? pairingFailure =
                await EnsureDevicePairedAsync<SwitchClinicResponse>(
                    deviceId,
                    targetCustomerId,
                    now,
                    cancellationToken);
            if (pairingFailure is not null)
                return pairingFailure;
        }

        if (targetCustomerId == activeCustomerId)
        {
            AuthProviderRecord? sameProvider = await _providers.GetByIdAsync(
                activeCustomerId,
                activeProviderId,
                cancellationToken);

            if (sameProvider is null)
            {
                return Fail<SwitchClinicResponse>(
                    AuthErrorCodes.ProviderNotFound,
                    "The current provider could not be found.",
                    404);
            }

            SwitchClinicResponse sameSession = await CreateSwitchResponseAsync(
                sameProvider,
                now,
                request.RefreshToken,
                deviceId,
                cancellationToken);
            return ServiceResponse.Success(sameSession, 200);
        }

        IReadOnlyList<ProviderClinicMembershipRecord> memberships =
            await _memberships.ListForProviderAsync(activeCustomerId, activeProviderId, cancellationToken);

        ProviderClinicMembershipRecord? targetMembership = memberships
            .FirstOrDefault(item => item.CustomerId == targetCustomerId);

        if (targetMembership is null)
        {
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicSwitchForbidden,
                "The provider is not a member of the requested clinic.",
                403);
        }

        AuthProviderRecord? targetProvider = await _providers.GetByIdAsync(
            targetMembership.CustomerId,
            targetMembership.ProviderId,
            cancellationToken);

        if (targetProvider is null)
        {
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicMembershipNotFound,
                "The target clinic provider could not be found.",
                404);
        }

        if (IsCurrentlyLocked(targetProvider, now))
            return AccountLocked<SwitchClinicResponse>();

        SwitchClinicResponse session = await CreateSwitchResponseAsync(
            targetProvider,
            now,
            request.RefreshToken,
            deviceId,
            cancellationToken);

        return ServiceResponse.Success(session, 200);
    }

    private async Task<ServiceResponse<T>?> EnsureDevicePairedAsync<T>(
        string deviceId,
        Guid customerId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(deviceId, out Guid deviceGuid))
        {
            return Fail<T>(
                AuthErrorCodes.DeviceNotPaired,
                "device_id must be a valid GUID.",
                401);
        }

        DevicePairingRecord? pairing = await _devicePairings.GetByDeviceAndCustomerAsync(
            deviceGuid,
            customerId,
            cancellationToken);

        if (pairing is null || pairing.PairedAt is null)
        {
            return Fail<T>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401);
        }

        if (pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now))
        {
            return Fail<T>(
                AuthErrorCodes.DeviceLocked,
                "The device is locked.",
                401);
        }

        return null;
    }

    private async Task<SwitchClinicResponse> CreateSwitchResponseAsync(
        AuthProviderRecord provider,
        DateTimeOffset now,
        string? previousRefreshToken,
        string? deviceId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(previousRefreshToken))
            await _refreshTokens.RevokeAsync(previousRefreshToken, now, cancellationToken);

        Guid sessionId = Guid.NewGuid();
        AccessTokenResult accessToken = _jwtTokens.GenerateAccessToken(
            provider,
            now,
            new AccessTokenContext
            {
                DeviceId = deviceId,
                SessionId = sessionId
            });

        IssuedRefreshToken refreshToken = await _refreshTokens.IssueAsync(
            provider.Id,
            provider.CustomerId,
            now,
            cancellationToken,
            familyId: sessionId,
            deviceId: deviceId);

        return new SwitchClinicResponse
        {
            AccessToken = accessToken.Token,
            RefreshToken = refreshToken.RawToken,
            ExpiresAt = accessToken.ExpiresAt,
            User = await MapUserAsync(provider, cancellationToken)
        };
    }

    private async Task<LoginResponse> CreateLoginResponseAsync(
        AuthProviderRecord provider,
        DateTimeOffset now,
        string? deviceId,
        CancellationToken cancellationToken)
    {
        Guid sessionId = Guid.NewGuid();
        AccessTokenResult accessToken = _jwtTokens.GenerateAccessToken(
            provider,
            now,
            new AccessTokenContext
            {
                DeviceId = deviceId,
                SessionId = sessionId
            });

        IssuedRefreshToken refreshToken = await _refreshTokens.IssueAsync(
            provider.Id,
            provider.CustomerId,
            now,
            cancellationToken,
            familyId: sessionId,
            deviceId: deviceId);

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

    private static ClinicMembershipResponse MapMembership(ProviderClinicMembershipRecord membership) =>
        new()
        {
            CustomerId = membership.CustomerId.ToString(),
            ProviderId = membership.ProviderId,
            ClinicDisplayName = membership.ClinicDisplayName,
            SyncScope = MobileSyncScopeMapper.ToContract(membership.SyncScope),
            ScopeVersion = membership.ScopeVersion,
            RoleName = membership.RoleName,
            IsActive = membership.IsActive
        };

    private static bool TryResolveIdentity(
        ClaimsPrincipal principal,
        out Guid customerId,
        out string providerId)
    {
        customerId = Guid.Empty;
        providerId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? string.Empty;

        string? customerIdValue = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        return !string.IsNullOrWhiteSpace(providerId) &&
               GuidValidator.BeValidNonEmptyGuid(customerIdValue) &&
               Guid.TryParse(customerIdValue, out customerId);
    }

    private static string? NormalizeDeviceId(string? deviceId) =>
        string.IsNullOrWhiteSpace(deviceId) ? null : deviceId.Trim();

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
