using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Sessions;

public sealed class AuthService(
    IAuthProviderRepository providers,
    IProviderClinicMembershipRepository memberships,
    ICustomerDefaultCurrencyRepository customerDefaultCurrencies,
    IDevicePairingRepository devicePairings,
    IProviderPasswordProtector passwordProtector,
    IJwtTokenService jwtTokens,
    IRefreshTokenService refreshTokens,
    ISessionRefreshTokenService sessionRefresh,
    IAuthAuditService audit) : IAuthSessionService, IClinicMembershipService
{
    private readonly IAuthProviderRepository _providers = providers;
    private readonly IProviderClinicMembershipRepository _memberships = memberships;
    private readonly ICustomerDefaultCurrencyRepository _customerDefaultCurrencies = customerDefaultCurrencies;
    private readonly IDevicePairingRepository _devicePairings = devicePairings;
    private readonly IProviderPasswordProtector _passwordProtector = passwordProtector;
    private readonly IJwtTokenService _jwtTokens = jwtTokens;
    private readonly IRefreshTokenService _refreshTokens = refreshTokens;
    private readonly ISessionRefreshTokenService _sessionRefresh = sessionRefresh;
    private readonly IAuthAuditService _audit = audit;

    public async Task<ServiceResponse<AuthUserResponse>> LoginAsync(
        ClaimsPrincipal principal,
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        string? deviceId = NormalizeDeviceId(request.DeviceId);
        Guid? customerId = GuidValidator.BeValidNonEmptyGuid(request.CustomerId)
            ? Guid.Parse(request.CustomerId!)
            : null;

        if (!TryGetDeviceSession(principal, out Guid sessionCustomerId, out Guid sessionDeviceId))
        {
            await AuditLoginFailedAsync(
                customerId,
                providerId: null,
                deviceId,
                AuthErrorCodes.DeviceSessionRequired,
                cancellationToken);
            return Fail<AuthUserResponse>(
                AuthErrorCodes.DeviceSessionRequired,
                "A device session is required.",
                401);
        }

        if (customerId != sessionCustomerId ||
            !Guid.TryParse(deviceId, out Guid requestDeviceId) ||
            requestDeviceId != sessionDeviceId)
        {
            await AuditLoginFailedAsync(
                customerId,
                providerId: null,
                sessionDeviceId.ToString(),
                AuthErrorCodes.DeviceSessionMismatch,
                cancellationToken);
            return Fail<AuthUserResponse>(
                AuthErrorCodes.DeviceSessionMismatch,
                "The device session does not match this login.",
                403);
        }

        deviceId = sessionDeviceId.ToString();

        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            await AuditLoginFailedAsync(
                sessionCustomerId,
                providerId: null,
                deviceId,
                AuthErrorCodes.InvalidCredentials,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        ServiceResponse<AuthUserResponse>? pairingFailure =
            await EnsureDevicePairedAsync<AuthUserResponse>(deviceId, sessionCustomerId, now, cancellationToken);
        if (pairingFailure is not null)
        {
            await AuditLoginFailedAsync(
                sessionCustomerId,
                providerId: null,
                deviceId,
                AuthErrorCodes.DeviceNotPaired,
                cancellationToken);
            return pairingFailure;
        }

        AuthProviderRecord? provider = await _providers.GetByUsernameAsync(
            sessionCustomerId,
            request.Username,
            cancellationToken);

        if (provider is null)
        {
            await AuditLoginFailedAsync(
                customerId,
                providerId: null,
                deviceId,
                AuthErrorCodes.InvalidCredentials,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        if (IsCurrentlyLocked(provider, now))
        {
            await AuditAccountLockedAsync(provider, deviceId, cancellationToken);
            return AccountLocked<AuthUserResponse>();
        }

        if (!_passwordProtector.VerifyPlaintext(request.Password, provider.Password))
        {
            await _providers.UpdateLoginFailureAsync(provider.Id, now, cancellationToken);
            if (WillLockAfterFailure(provider, now))
            {
                await AuditAccountLockedAsync(provider, deviceId, cancellationToken);
                return AccountLocked<AuthUserResponse>();
            }

            await AuditLoginFailedAsync(
                customerId,
                provider.Id,
                deviceId,
                AuthErrorCodes.InvalidCredentials,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        await _providers.UpdateLoginSuccessAsync(provider.Id, now, cancellationToken);
        AuthUserResponse response = await MapUserAsync(provider, cancellationToken);
        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.LoginSucceeded,
                OccurredAt = now,
                ProviderId = provider.Id,
                CustomerId = provider.CustomerId,
                DeviceId = deviceId,
                Succeeded = true
            },
            cancellationToken);

        return ServiceResponse.Success(response, 200);
    }

    public async Task<ServiceResponse<RefreshResponse>> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        string? deviceId = NormalizeDeviceId(request.DeviceId);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await AuditRefreshFailedAsync(deviceId, AuthErrorCodes.InvalidRefreshToken, cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        string refreshToken = request.RefreshToken.Trim();

        SessionRefreshIdentity? coreRefresh = _jwtTokens.TryReadCoreRefresh(refreshToken);
        if (coreRefresh is not null)
            return await RefreshCoreSessionAsync(coreRefresh, now, cancellationToken);

        SessionRefreshIdentity? deviceRefresh = _jwtTokens.TryReadDeviceRefresh(refreshToken);
        if (deviceRefresh is not null)
            return await RefreshDeviceSessionAsync(deviceRefresh, now, cancellationToken);

        IssuedRefreshToken? rotated = await _refreshTokens.ValidateAndRotateAsync(
            refreshToken,
            now,
            cancellationToken);

        if (rotated is null)
        {
            await AuditRefreshFailedAsync(deviceId, AuthErrorCodes.InvalidRefreshToken, cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        deviceId = deviceId ?? rotated.DeviceId;
        if (deviceId is not null)
        {
            ServiceResponse<RefreshResponse>? pairingFailure =
                await EnsureDevicePairedAsync<RefreshResponse>(
                    deviceId,
                    rotated.CustomerId,
                    now,
                    cancellationToken);
            if (pairingFailure is not null)
            {
                await AuditRefreshFailedAsync(deviceId, AuthErrorCodes.DeviceNotPaired, cancellationToken);
                return pairingFailure;
            }
        }

        AuthProviderRecord? provider = await _providers.GetByIdAsync(
            rotated.CustomerId,
            rotated.ProviderId,
            cancellationToken);

        if (provider is null)
        {
            await AuditRefreshFailedAsync(deviceId, AuthErrorCodes.InvalidRefreshToken, cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        AccessTokenResult accessToken = _jwtTokens.GenerateAccessToken(
            provider,
            now,
            new AccessTokenContext
            {
                DeviceId = deviceId,
                SessionId = rotated.FamilyId
            });

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshSucceeded,
                OccurredAt = now,
                ProviderId = provider.Id,
                CustomerId = provider.CustomerId,
                DeviceId = deviceId,
                SessionId = rotated.FamilyId.ToString(),
                Succeeded = true
            },
            cancellationToken);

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
        DateTimeOffset now = DateTimeOffset.UtcNow;
        string? deviceId = null;

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
            await RevokePresentedRefreshAsync(request.RefreshToken, now, cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.Logout,
                OccurredAt = now,
                DeviceId = deviceId,
                Succeeded = true
            },
            cancellationToken);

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
        string? deviceId,
        CancellationToken cancellationToken)
    {
        if (TryGetDeviceSession(principal, out Guid sessionCustomerId, out Guid sessionDeviceId))
        {
            return await ListClinicsForDeviceAsync(
                sessionCustomerId,
                sessionDeviceId,
                cancellationToken);
        }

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

        string? resolvedDeviceId = NormalizeDeviceId(deviceId)
            ?? principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value;

        if (resolvedDeviceId is not null && Guid.TryParse(resolvedDeviceId, out Guid deviceGuid))
        {
            IReadOnlyList<DevicePairingRecord> pairings =
                await _devicePairings.ListByDeviceIdAsync(deviceGuid, cancellationToken);
            HashSet<Guid> pairedCustomerIds =
            [
                .. pairings
                    .Where(item => item.CustomerId is not null && item.PairedAt is not null)
                    .Select(item => item.CustomerId!.Value)
            ];

            memberships = memberships
                .Where(item => pairedCustomerIds.Contains(item.CustomerId))
                .ToList();
        }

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
        if (!TryGetDeviceSession(principal, out Guid activeCustomerId, out Guid sessionDeviceId))
        {
            await AuditSwitchFailedAsync(
                principal,
                fromCustomerId: null,
                toCustomerId: null,
                AuthErrorCodes.DeviceSessionRequired,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceSessionRequired,
                "A device session is required.",
                401);
        }

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId))
        {
            await AuditSwitchFailedAsync(
                principal,
                activeCustomerId,
                null,
                AuthErrorCodes.ClinicSwitchForbidden,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicSwitchForbidden,
                "customer_id must be a valid non-empty GUID.",
                422);
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid targetCustomerId = Guid.Parse(request.CustomerId!);
        string? deviceId = NormalizeDeviceId(request.DeviceId);

        if (!Guid.TryParse(deviceId, out Guid requestDeviceId) || requestDeviceId != sessionDeviceId)
        {
            await AuditSwitchFailedAsync(
                principal,
                activeCustomerId,
                targetCustomerId,
                AuthErrorCodes.DeviceSessionMismatch,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceSessionMismatch,
                "The device session does not match this clinic switch.",
                403);
        }

        ServiceResponse<SwitchClinicResponse>? pairingFailure =
            await EnsureDevicePairedAsync<SwitchClinicResponse>(
                sessionDeviceId.ToString(),
                targetCustomerId,
                now,
                cancellationToken);
        if (pairingFailure is not null)
        {
            await AuditSwitchFailedAsync(
                principal,
                activeCustomerId,
                targetCustomerId,
                pairingFailure.Errors![0].Code,
                cancellationToken);
            return pairingFailure;
        }

        DevicePairingRecord? pairing = await _devicePairings.GetByDeviceAndCustomerAsync(
            sessionDeviceId,
            targetCustomerId,
            cancellationToken);
        if (pairing is null || string.IsNullOrWhiteSpace(pairing.ProductId))
        {
            await AuditSwitchFailedAsync(
                principal,
                activeCustomerId,
                targetCustomerId,
                AuthErrorCodes.DeviceNotPaired,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401);
        }

        DeviceSessionTokens session = _jwtTokens.GenerateDeviceSession(
            targetCustomerId,
            pairing.ProductId,
            sessionDeviceId,
            now);
        await IssuedSessionRefreshRecorder.RecordAsync(
            _jwtTokens,
            _sessionRefresh,
            session.RefreshToken,
            now,
            cancellationToken);

        if (TryReadSessionId(principal) is { } previousSession && previousSession != session.SessionId)
            await _sessionRefresh.RevokeFamilyAsync(previousSession, now, cancellationToken);

        await AuditSwitchSucceededAsync(
            principal,
            activeCustomerId,
            targetCustomerId,
            sessionDeviceId.ToString(),
            cancellationToken);

        return ServiceResponse.Success(
            new SwitchClinicResponse
            {
                AccessToken = session.AccessToken,
                RefreshToken = session.RefreshToken,
                ExpiresAt = session.ExpiresAt
            },
            200);
    }

    public async Task<ServiceResponse<object?>> UnpairClinicAsync(
        ClaimsPrincipal principal,
        UnpairClinicRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetDeviceSession(principal, out Guid sessionCustomerId, out Guid sessionDeviceId))
        {
            await AuditUnpairFailedAsync(
                principal,
                customerId: null,
                request.DeviceId,
                AuthErrorCodes.DeviceSessionRequired,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.DeviceSessionRequired,
                "A device session is required.",
                401);
        }

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId) ||
            !GuidValidator.BeValidNonEmptyGuid(request.DeviceId))
        {
            return Fail<object?>(
                AuthErrorCodes.ClinicNotPairedOnDevice,
                "customer_id and device_id must be valid non-empty GUIDs.",
                422);
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid targetCustomerId = Guid.Parse(request.CustomerId!);
        Guid requestDeviceId = Guid.Parse(request.DeviceId!);

        if (requestDeviceId != sessionDeviceId)
        {
            await AuditUnpairFailedAsync(
                principal,
                targetCustomerId,
                request.DeviceId,
                AuthErrorCodes.DeviceSessionMismatch,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.DeviceSessionMismatch,
                "The device session does not match this clinic removal.",
                403);
        }

        if (targetCustomerId != sessionCustomerId)
        {
            ServiceResponse<object?>? foreignPairing = await EnsureDevicePairedAsync<object?>(
                sessionDeviceId.ToString(),
                targetCustomerId,
                now,
                cancellationToken);
            if (foreignPairing is not null)
            {
                await AuditUnpairFailedAsync(
                    principal,
                    targetCustomerId,
                    sessionDeviceId.ToString(),
                    foreignPairing.Errors![0].Code,
                    cancellationToken);
                return foreignPairing;
            }

            await AuditUnpairFailedAsync(
                principal,
                targetCustomerId,
                sessionDeviceId.ToString(),
                AuthErrorCodes.DeviceNotPaired,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401);
        }

        ServiceResponse<object?>? pairingFailure = await EnsureDevicePairedAsync<object?>(
            sessionDeviceId.ToString(),
            targetCustomerId,
            now,
            cancellationToken);
        if (pairingFailure is not null)
        {
            if (pairingFailure.Errors![0].Code == AuthErrorCodes.DeviceNotPaired)
            {
                await AuditUnpairFailedAsync(
                    principal,
                    targetCustomerId,
                    sessionDeviceId.ToString(),
                    AuthErrorCodes.ClinicNotPairedOnDevice,
                    cancellationToken);
                return Fail<object?>(
                    AuthErrorCodes.ClinicNotPairedOnDevice,
                    "This device is not paired to the requested clinic.",
                    404);
            }

            await AuditUnpairFailedAsync(
                principal,
                targetCustomerId,
                sessionDeviceId.ToString(),
                pairingFailure.Errors[0].Code,
                cancellationToken);
            return pairingFailure;
        }

        bool removed = await _devicePairings.RemoveByDeviceAndCustomerAsync(
            sessionDeviceId,
            targetCustomerId,
            cancellationToken);

        if (!removed)
        {
            await AuditUnpairFailedAsync(
                principal,
                targetCustomerId,
                sessionDeviceId.ToString(),
                AuthErrorCodes.ClinicNotPairedOnDevice,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.ClinicNotPairedOnDevice,
                "This device is not paired to the requested clinic.",
                404);
        }

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
            await RevokePresentedRefreshFamilyAsync(request.RefreshToken, now, cancellationToken);

        if (TryReadSessionId(principal) is { } activeSession)
            await _sessionRefresh.RevokeFamilyAsync(activeSession, now, cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicRemoved,
                OccurredAt = now,
                ProviderId = ProviderIdForAudit(principal),
                CustomerId = targetCustomerId,
                FromCustomerId = sessionCustomerId,
                DeviceId = sessionDeviceId.ToString(),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["was_active"] = (targetCustomerId == sessionCustomerId).ToString()
                }
            },
            cancellationToken);

        return ServiceResponse.Success<object?>(null, 204);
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

    private static string? ProviderIdForAudit(ClaimsPrincipal principal)
    {
        if (string.Equals(
                principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value,
                AuthTokenKinds.Device,
                StringComparison.Ordinal))
        {
            return null;
        }

        return principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    private static bool TryGetDeviceSession(
        ClaimsPrincipal principal,
        out Guid customerId,
        out Guid deviceId)
    {
        customerId = Guid.Empty;
        deviceId = Guid.Empty;
        if (principal.Identity?.IsAuthenticated != true)
            return false;

        if (!string.Equals(
                principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value,
                AuthTokenKinds.Device,
                StringComparison.Ordinal))
        {
            return false;
        }

        string? customerValue = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        string? deviceValue = principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value;
        return Guid.TryParse(customerValue, out customerId) &&
               customerId != Guid.Empty &&
               Guid.TryParse(deviceValue, out deviceId) &&
               deviceId != Guid.Empty;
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

    private Task AuditSwitchSucceededAsync(
        ClaimsPrincipal principal,
        Guid fromCustomerId,
        Guid toCustomerId,
        string? deviceId,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicSwitchSucceeded,
                OccurredAt = DateTimeOffset.UtcNow,
                ProviderId = ProviderIdForAudit(principal),
                FromCustomerId = fromCustomerId,
                ToCustomerId = toCustomerId,
                CustomerId = toCustomerId,
                DeviceId = deviceId,
                Succeeded = true
            },
            cancellationToken);

    private Task AuditSwitchFailedAsync(
        ClaimsPrincipal principal,
        Guid? fromCustomerId,
        Guid? toCustomerId,
        string failureReason,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicSwitchFailed,
                OccurredAt = DateTimeOffset.UtcNow,
                ProviderId = ProviderIdForAudit(principal),
                FromCustomerId = fromCustomerId,
                ToCustomerId = toCustomerId,
                CustomerId = toCustomerId ?? fromCustomerId,
                DeviceId = principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private Task AuditLoginFailedAsync(
        Guid? customerId,
        string? providerId,
        string? deviceId,
        string failureReason,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.LoginFailed,
                OccurredAt = DateTimeOffset.UtcNow,
                ProviderId = providerId,
                CustomerId = customerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private Task AuditAccountLockedAsync(
        AuthProviderRecord provider,
        string? deviceId,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.AccountLocked,
                OccurredAt = DateTimeOffset.UtcNow,
                ProviderId = provider.Id,
                CustomerId = provider.CustomerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = AuthErrorCodes.AccountLocked
            },
            cancellationToken);

    private Task AuditRefreshFailedAsync(
        string? deviceId,
        string failureReason,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshFailed,
                OccurredAt = DateTimeOffset.UtcNow,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private async Task<ServiceResponse<ClinicsResponse>> ListClinicsForDeviceAsync(
        Guid sessionCustomerId,
        Guid sessionDeviceId,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<DevicePairingRecord> pairings =
            await _devicePairings.ListByDeviceIdAsync(sessionDeviceId, cancellationToken);

        List<ClinicMembershipResponse> clinics = pairings
            .Where(item => item.CustomerId is not null && item.PairedAt is not null)
            .Select(item => new ClinicMembershipResponse
            {
                CustomerId = item.CustomerId!.Value.ToString(),
                ProviderId = string.Empty,
                ClinicDisplayName = null,
                SyncScope = MobileSyncScopeCodes.FullClinic,
                ScopeVersion = 1,
                RoleName = null,
                IsActive = true,
            })
            .OrderBy(item => item.CustomerId, StringComparer.Ordinal)
            .ToList();

        return ServiceResponse.Success(
            new ClinicsResponse
            {
                ActiveCustomerId = sessionCustomerId.ToString(),
                Clinics = clinics,
            },
            200);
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

    private Task AuditUnpairFailedAsync(
        ClaimsPrincipal principal,
        Guid? customerId,
        string? deviceId,
        string failureReason,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicUnpairFailed,
                OccurredAt = DateTimeOffset.UtcNow,
                ProviderId = ProviderIdForAudit(principal),
                CustomerId = customerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private async Task<ServiceResponse<RefreshResponse>> RefreshCoreSessionAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        SessionRefreshInspection inspection = await _sessionRefresh.InspectAsync(
            presented,
            now,
            cancellationToken);
        if (inspection.Status != SessionRefreshStatus.Active || inspection.Active is null)
        {
            await AuditRefreshFailedAsync(deviceId: null, AuthErrorCodes.InvalidRefreshToken, cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        SessionRefreshIdentity active = inspection.Active;
        CoreSessionTokens session = _jwtTokens.GenerateCoreSession(
            active.CustomerId,
            active.ProductId,
            now,
            active.SessionId);
        SessionRefreshIdentity issued = await IssuedSessionRefreshRecorder.RecordAsync(
            _jwtTokens,
            _sessionRefresh,
            session.RefreshToken,
            now,
            cancellationToken);
        await _sessionRefresh.RevokeReplacedAsync(presented.TokenId, issued.TokenId, now, cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshSucceeded,
                OccurredAt = now,
                CustomerId = active.CustomerId,
                SessionId = session.SessionId.ToString(),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["product_id"] = session.ProductId,
                    ["token_kind"] = AuthTokenKinds.Core
                }
            },
            cancellationToken);

        return ServiceResponse.Success(
            new RefreshResponse
            {
                AccessToken = session.AccessToken,
                RefreshToken = session.RefreshToken,
                ExpiresAt = session.ExpiresAt
            },
            200);
    }

    private async Task<ServiceResponse<RefreshResponse>> RefreshDeviceSessionAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        SessionRefreshInspection inspection = await _sessionRefresh.InspectAsync(
            presented,
            now,
            cancellationToken);
        if (inspection.Status != SessionRefreshStatus.Active ||
            inspection.Active is not { DeviceId: { } deviceId } ||
            deviceId == Guid.Empty)
        {
            await AuditRefreshFailedAsync(
                presented.DeviceId?.ToString("D"),
                AuthErrorCodes.InvalidRefreshToken,
                cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        SessionRefreshIdentity active = inspection.Active;
        string device = deviceId.ToString("D");
        ServiceResponse<RefreshResponse>? pairingFailure =
            await EnsureDevicePairedAsync<RefreshResponse>(
                device,
                active.CustomerId,
                now,
                cancellationToken);
        if (pairingFailure is not null)
        {
            await AuditRefreshFailedAsync(device, pairingFailure.Errors![0].Code, cancellationToken);
            return pairingFailure;
        }

        DevicePairingRecord? pairing = await _devicePairings.GetByDeviceAndCustomerAsync(
            deviceId,
            active.CustomerId,
            cancellationToken);
        if (pairing is null ||
            !string.Equals(pairing.ProductId, active.ProductId, StringComparison.Ordinal))
        {
            await AuditRefreshFailedAsync(device, AuthErrorCodes.InvalidRefreshToken, cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        DeviceSessionTokens session = _jwtTokens.GenerateDeviceSession(
            active.CustomerId,
            active.ProductId,
            deviceId,
            now,
            active.SessionId);
        SessionRefreshIdentity issued = await IssuedSessionRefreshRecorder.RecordAsync(
            _jwtTokens,
            _sessionRefresh,
            session.RefreshToken,
            now,
            cancellationToken);
        await _sessionRefresh.RevokeReplacedAsync(presented.TokenId, issued.TokenId, now, cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshSucceeded,
                OccurredAt = now,
                CustomerId = active.CustomerId,
                DeviceId = session.DeviceId,
                SessionId = session.SessionId.ToString(),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["product_id"] = session.ProductId,
                    ["token_kind"] = AuthTokenKinds.Device
                }
            },
            cancellationToken);

        return ServiceResponse.Success(
            new RefreshResponse
            {
                AccessToken = session.AccessToken,
                RefreshToken = session.RefreshToken,
                ExpiresAt = session.ExpiresAt
            },
            200);
    }

    private async Task RevokePresentedRefreshAsync(
        string refreshToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        string token = refreshToken.Trim();
        SessionRefreshIdentity? signed = _jwtTokens.TryReadCoreRefresh(token)
            ?? _jwtTokens.TryReadDeviceRefresh(token);
        if (signed is not null)
        {
            await _sessionRefresh.RevokePresentedAsync(signed, revokedAt, cancellationToken);
            return;
        }

        await _refreshTokens.RevokeAsync(token, revokedAt, cancellationToken);
    }

    private async Task RevokePresentedRefreshFamilyAsync(
        string refreshToken,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        string token = refreshToken.Trim();
        SessionRefreshIdentity? signed = _jwtTokens.TryReadCoreRefresh(token)
            ?? _jwtTokens.TryReadDeviceRefresh(token);
        if (signed is not null)
        {
            await _sessionRefresh.RevokePresentedAsync(signed, revokedAt, cancellationToken);
            return;
        }

        await _refreshTokens.RevokeFamilyByRawTokenAsync(token, revokedAt, cancellationToken);
    }

    private static Guid? TryReadSessionId(ClaimsPrincipal principal)
    {
        string? value = principal.FindFirst(SecurityClaimTypes.SessionId)?.Value;
        return Guid.TryParse(value, out Guid sessionId) && sessionId != Guid.Empty
            ? sessionId
            : null;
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
