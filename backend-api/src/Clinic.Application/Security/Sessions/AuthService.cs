using System.Security.Claims;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Sessions;

public sealed class AuthService(
    IAuthOperatorRepository operators,
    IAuthProviderRepository providers,
    IProviderClinicMembershipRepository memberships,
    ICustomerDefaultCurrencyRepository customerDefaultCurrencies,
    IDevicePairingRepository devicePairings,
    IProviderPasswordProtector passwordProtector,
    ISessionRefreshTokenService sessionRefresh,
    IOperatorSessionService operatorSessions,
    IAuthContextAccessor authContext,
    IAuthAuditService audit,
    TimeProvider timeProvider) : IAuthSessionService, IClinicMembershipService
{
    private readonly IAuthOperatorRepository _operators = operators;
    private readonly IAuthProviderRepository _providers = providers;
    private readonly IProviderClinicMembershipRepository _memberships = memberships;
    private readonly ICustomerDefaultCurrencyRepository _customerDefaultCurrencies = customerDefaultCurrencies;
    private readonly IDevicePairingRepository _devicePairings = devicePairings;
    private readonly IProviderPasswordProtector _passwordProtector = passwordProtector;
    private readonly ISessionRefreshTokenService _sessionRefresh = sessionRefresh;
    private readonly IOperatorSessionService _operatorSessions = operatorSessions;
    private readonly IAuthContextAccessor _authContext = authContext;
    private readonly IAuthAuditService _audit = audit;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<ServiceResponse<AuthUserResponse>> LoginAsync(
        ClaimsPrincipal principal,
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        string? deviceId = NormalizeDeviceId(request.DeviceId);
        Guid? customerId = GuidValidator.BeValidNonEmptyGuid(request.CustomerId)
            ? Guid.Parse(request.CustomerId!)
            : null;

        if (!TryResolveDeviceContext(principal, out DeviceAuthContext? deviceSession) ||
            deviceSession is null)
        {
            await AuditLoginFailedAsync(
                customerId,
                operatorId: null,
                providerId: null,
                deviceId,
                AuthErrorCodes.DeviceSessionRequired,
                now,
                cancellationToken);
            return Fail<AuthUserResponse>(
                AuthErrorCodes.DeviceSessionRequired,
                "A device session is required.",
                401);
        }

        if (customerId != deviceSession.CustomerId ||
            !Guid.TryParse(deviceId, out Guid requestDeviceId) ||
            requestDeviceId != deviceSession.DeviceId)
        {
            await AuditLoginFailedAsync(
                customerId,
                operatorId: null,
                providerId: null,
                deviceSession.DeviceId.ToString("D"),
                AuthErrorCodes.DeviceSessionMismatch,
                now,
                cancellationToken);
            return Fail<AuthUserResponse>(
                AuthErrorCodes.DeviceSessionMismatch,
                "The device session does not match this login.",
                403);
        }

        string normalizedDeviceId = deviceSession.DeviceId.ToString("D");

        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            await AuditLoginFailedAsync(
                deviceSession.CustomerId,
                operatorId: null,
                providerId: null,
                normalizedDeviceId,
                AuthErrorCodes.InvalidCredentials,
                now,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        (DevicePairingRecord? pairing, ServiceResponse<AuthUserResponse>? pairingFailure) =
            await EnsureDevicePairedAsync<AuthUserResponse>(
                deviceSession.DeviceId,
                deviceSession.CustomerId,
                deviceSession.RegistrationId,
                now,
                cancellationToken);
        if (pairingFailure is not null || pairing is null)
        {
            await AuditLoginFailedAsync(
                deviceSession.CustomerId,
                operatorId: null,
                providerId: null,
                normalizedDeviceId,
                pairingFailure?.Errors?[0].Code ?? AuthErrorCodes.DeviceNotPaired,
                now,
                cancellationToken);
            return pairingFailure ?? Fail<AuthUserResponse>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401);
        }

        AuthOperatorLookupResult lookup = await _operators.FindByCustomerAndUsernameAsync(
            deviceSession.CustomerId,
            request.Username,
            cancellationToken);

        if (lookup.IsAmbiguous || lookup.Operator is null)
        {
            await AuditLoginFailedAsync(
                customerId,
                operatorId: null,
                providerId: null,
                normalizedDeviceId,
                AuthErrorCodes.InvalidCredentials,
                now,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        AuthOperatorRecord operatorAccount = lookup.Operator;

        if (OperatorAuthentication.IsDisabled(operatorAccount) ||
            OperatorAuthentication.IsExpired(operatorAccount, now))
        {
            await _operatorSessions.RevokeByOperatorAndCustomerAsync(
                operatorAccount.Id,
                operatorAccount.CustomerId,
                "operator_ineligible",
                cancellationToken);

            await AuditLoginFailedAsync(
                customerId,
                operatorAccount.Id,
                operatorAccount.ProviderId,
                normalizedDeviceId,
                AuthErrorCodes.InvalidCredentials,
                now,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        if (operatorAccount.IsProviderUnlinkedOrIneligible ||
            string.IsNullOrWhiteSpace(operatorAccount.ProviderId))
        {
            await _operatorSessions.RevokeByOperatorAndCustomerAsync(
                operatorAccount.Id,
                operatorAccount.CustomerId,
                "provider_deactivated",
                cancellationToken);

            await AuditLoginFailedAsync(
                customerId,
                operatorAccount.Id,
                operatorAccount.ProviderId,
                normalizedDeviceId,
                AuthErrorCodes.ProviderDeactivated,
                now,
                cancellationToken);

            return ProviderDeactivated<AuthUserResponse>();
        }

        if (OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now))
        {
            await AuditAccountLockedAsync(operatorAccount, normalizedDeviceId, now, cancellationToken);
            return AccountLocked<AuthUserResponse>();
        }

        if (!_passwordProtector.VerifyPlaintext(request.Password, operatorAccount.Password))
        {
            AuthOperatorRecord? afterFailure = await _operators.RecordLoginFailureAsync(
                operatorAccount.CustomerId,
                operatorAccount.Id,
                now,
                cancellationToken);
            if (afterFailure is not null && OperatorAuthentication.IsMobileLocked(afterFailure, now))
            {
                await AuditAccountLockedAsync(afterFailure, normalizedDeviceId, now, cancellationToken);
                return AccountLocked<AuthUserResponse>();
            }

            await AuditLoginFailedAsync(
                customerId,
                operatorAccount.Id,
                operatorAccount.ProviderId,
                normalizedDeviceId,
                AuthErrorCodes.InvalidCredentials,
                now,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        AuthOperatorRecord? current = await _operators.GetByIdAsync(
            operatorAccount.CustomerId,
            operatorAccount.Id,
            cancellationToken);
        ServiceResponse<AuthUserResponse>? revalidationFailure = await RejectIfLoginNoLongerAllowedAsync(
            current,
            request.Password,
            customerId,
            normalizedDeviceId,
            now,
            cancellationToken);
        if (revalidationFailure is not null)
            return revalidationFailure;

        operatorAccount = current!;

        AuthProviderRecord? provider = await _providers.GetIncludingDeactivatedByIdAsync(
            operatorAccount.CustomerId,
            operatorAccount.ProviderId!,
            cancellationToken);
        if (provider is null || provider.IsDeactivated)
        {
            await AuditLoginFailedAsync(
                customerId,
                operatorAccount.Id,
                operatorAccount.ProviderId,
                normalizedDeviceId,
                AuthErrorCodes.ProviderDeactivated,
                now,
                cancellationToken);
            return ProviderDeactivated<AuthUserResponse>();
        }

        IssuedOperatorSession? operatorSession = await _operatorSessions.IssueAndCompleteLoginAsync(
            provider.Id,
            provider.CustomerId,
            pairing.Id,
            deviceSession.DeviceId,
            deviceSession.SessionId,
            operatorAccount.Id,
            operatorAccount.Password,
            cancellationToken);

        if (operatorSession is null)
        {
            return await FailLoginAfterUnsuccessfulIssuanceAsync(
                operatorAccount,
                provider.Id,
                request.Password,
                customerId,
                normalizedDeviceId,
                now,
                cancellationToken);
        }

        AuthUserResponse response = await MapUserAsync(
            provider,
            operatorAccount.Id,
            issuedSession: operatorSession,
            activeSession: null,
            cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.LoginSucceeded,
                OccurredAt = now,
                OperatorId = operatorAccount.Id,
                ProviderId = provider.Id,
                CustomerId = provider.CustomerId,
                DeviceId = normalizedDeviceId,
                SessionId = operatorSession.SessionId.ToString("D"),
                Succeeded = true
            },
            cancellationToken);

        return ServiceResponse.Success(response, 200);
    }

    public async Task<ServiceResponse<RefreshResponse>> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        string? requestDeviceId = NormalizeDeviceId(request.DeviceId);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await AuditRefreshFailedAsync(
                requestDeviceId,
                customerId: null,
                sessionId: null,
                AuthErrorCodes.InvalidRefreshToken,
                now,
                cancellationToken);
            return InvalidRefreshToken<RefreshResponse>();
        }

        Guid? expectedDeviceId = null;
        if (requestDeviceId is not null)
        {
            if (!Guid.TryParse(requestDeviceId, out Guid parsedRequestDeviceId) || parsedRequestDeviceId == Guid.Empty)
            {
                await AuditRefreshFailedAsync(
                    requestDeviceId,
                    customerId: null,
                    sessionId: null,
                    AuthErrorCodes.InvalidRefreshToken,
                    now,
                    cancellationToken);
                return InvalidRefreshToken<RefreshResponse>();
            }

            expectedDeviceId = parsedRequestDeviceId;
        }

        SessionRefreshInspection rotated = await _sessionRefresh.RotateAsync(
            request.RefreshToken.Trim(),
            cancellationToken,
            expectedDeviceId);

        SessionRefreshIdentity? identity = rotated.Identity;
        string? auditDeviceId = identity?.DeviceId?.ToString("D") ?? requestDeviceId;
        string? auditSessionId = identity?.SessionId.ToString("D");

        if (rotated.Status == SessionRefreshStatus.DeviceMismatch)
        {
            await AuditRefreshFailedAsync(
                requestDeviceId,
                identity?.CustomerId,
                auditSessionId,
                AuthErrorCodes.InvalidRefreshToken,
                now,
                cancellationToken);

            return InvalidRefreshToken<RefreshResponse>();
        }

        if (rotated.Status == SessionRefreshStatus.ReuseDetected)
        {
            await _audit.RecordAsync(
                new AuthAuditEvent
                {
                    EventType = AuthAuditEventType.RefreshReuseDetected,
                    OccurredAt = now,
                    CustomerId = identity?.CustomerId,
                    DeviceId = auditDeviceId,
                    SessionId = auditSessionId,
                    Succeeded = false,
                    FailureReason = AuthErrorCodes.RefreshTokenReuseDetected
                },
                cancellationToken);

            return Fail<RefreshResponse>(
                AuthErrorCodes.RefreshTokenReuseDetected,
                "Refresh token reuse detected. The session has been revoked.",
                401);
        }

        if (rotated.Status == SessionRefreshStatus.Revoked)
        {
            await AuditRefreshFailedAsync(
                auditDeviceId,
                identity?.CustomerId,
                auditSessionId,
                AuthErrorCodes.SessionRevoked,
                now,
                cancellationToken);

            return Fail<RefreshResponse>(
                AuthErrorCodes.SessionRevoked,
                "The session has been revoked.",
                401);
        }

        if (rotated.Status == SessionRefreshStatus.Expired)
        {
            await AuditRefreshFailedAsync(
                auditDeviceId,
                identity?.CustomerId,
                auditSessionId,
                AuthErrorCodes.RefreshTokenExpired,
                now,
                cancellationToken);

            return Fail<RefreshResponse>(
                AuthErrorCodes.RefreshTokenExpired,
                "The refresh token has expired.",
                401);
        }

        if (rotated.Status == SessionRefreshStatus.DeviceLocked)
        {
            await AuditRefreshFailedAsync(
                auditDeviceId,
                identity?.CustomerId,
                auditSessionId,
                AuthErrorCodes.DeviceLocked,
                now,
                cancellationToken);

            return Fail<RefreshResponse>(
                AuthErrorCodes.DeviceLocked,
                "The device is locked.",
                401);
        }

        if (rotated.Status != SessionRefreshStatus.Rotated ||
            identity is null ||
            string.IsNullOrWhiteSpace(rotated.AccessToken) ||
            string.IsNullOrWhiteSpace(rotated.RefreshToken) ||
            rotated.AccessExpiresAt is null)
        {
            await AuditRefreshFailedAsync(
                auditDeviceId,
                identity?.CustomerId,
                auditSessionId,
                AuthErrorCodes.InvalidRefreshToken,
                now,
                cancellationToken);

            return InvalidRefreshToken<RefreshResponse>();
        }

        string tokenKindLabel = string.Equals(identity.TokenKind, AuthTokenKinds.CoreRefresh, StringComparison.Ordinal)
            ? AuthTokenKinds.Core
            : AuthTokenKinds.Device;

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshSucceeded,
                OccurredAt = now,
                OperatorId = _authContext.Operator?.OperatorId,
                ProviderId = _authContext.Operator?.ProviderId,
                CustomerId = identity.CustomerId,
                DeviceId = identity.DeviceId?.ToString("D"),
                SessionId = identity.SessionId.ToString("D"),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["product_id"] = identity.ProductId,
                    ["token_kind"] = tokenKindLabel
                }
            },
            cancellationToken);

        return ServiceResponse.Success(
            new RefreshResponse
            {
                AccessToken = rotated.AccessToken,
                RefreshToken = rotated.RefreshToken,
                ExpiresAt = rotated.AccessExpiresAt.Value
            },
            200);
    }

    public async Task<ServiceResponse<object?>> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken,
        string? providerSessionCredential = null)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        SessionRefreshIdentity? revokedSession = null;
        OperatorSessionRecord? revokedOperator = null;

        bool hadCredentialInput = false;

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            hadCredentialInput = true;
            revokedSession = await _sessionRefresh.RevokeByRefreshTokenAsync(
                request.RefreshToken.Trim(),
                "logout",
                cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(providerSessionCredential))
        {
            hadCredentialInput = true;
            revokedOperator = await _operatorSessions.RevokeByCredentialAsync(
                providerSessionCredential.Trim(),
                "logout",
                cancellationToken);
        }

        bool hasAuthenticatedContext = _authContext.Operator is not null
            || _authContext.Device is not null
            || _authContext.Core is not null;

        if (revokedSession is not null || revokedOperator is not null || hadCredentialInput || hasAuthenticatedContext)
        {
            await _audit.RecordAsync(
                new AuthAuditEvent
                {
                    EventType = AuthAuditEventType.Logout,
                    OccurredAt = now,
                    OperatorId = revokedOperator?.OperatorId ?? _authContext.Operator?.OperatorId,
                    ProviderId = revokedOperator?.ProviderId ?? _authContext.Operator?.ProviderId,
                    CustomerId = revokedSession?.CustomerId
                        ?? revokedOperator?.CustomerId
                        ?? _authContext.Operator?.CustomerId
                        ?? _authContext.Device?.CustomerId
                        ?? _authContext.Core?.CustomerId,
                    DeviceId = (revokedSession?.DeviceId
                        ?? revokedOperator?.DeviceId
                        ?? _authContext.Device?.DeviceId)?.ToString("D"),
                    SessionId = (revokedOperator?.Id ?? revokedSession?.SessionId)?.ToString("D"),
                    Succeeded = true
                },
                cancellationToken);
        }

        return ServiceResponse.Success<object?>(null, 204);
    }

    public async Task<ServiceResponse<AuthUserResponse>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        _ = principal;
        OperatorAuthContext? operatorSession = _authContext.Operator;
        if (operatorSession is null)
        {
            return Fail<AuthUserResponse>(
                AuthErrorCodes.ProviderSessionRequired,
                "A valid provider session is required.",
                401);
        }

        if (operatorSession.OperatorId == Guid.Empty)
        {
            await AuditCurrentUserFailedAsync(
                operatorSession,
                AuthErrorCodes.ProviderSessionInvalid,
                _timeProvider.GetUtcNow(),
                cancellationToken);
            return Fail<AuthUserResponse>(
                AuthErrorCodes.ProviderSessionInvalid,
                "The provider session is invalid.",
                401);
        }

        Guid operatorId = operatorSession.OperatorId;

        DateTimeOffset now = _timeProvider.GetUtcNow();
        AuthOperatorRecord? operatorAccount = await _operators.GetByIdAsync(
            operatorSession.CustomerId,
            operatorId,
            cancellationToken);

        if (operatorAccount is null ||
            OperatorAuthentication.IsDisabled(operatorAccount) ||
            OperatorAuthentication.IsExpired(operatorAccount, now) ||
            OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now))
        {
            if (operatorAccount is not null)
            {
                await _operatorSessions.RevokeByOperatorAndCustomerAsync(
                    operatorAccount.Id,
                    operatorAccount.CustomerId,
                    "operator_ineligible",
                    cancellationToken);
            }

            bool locked = operatorAccount is not null &&
                OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now);
            string failureCode = locked ? AuthErrorCodes.AccountLocked : AuthErrorCodes.ProviderSessionRevoked;
            await AuditCurrentUserFailedAsync(operatorSession, failureCode, now, cancellationToken);
            return Fail<AuthUserResponse>(
                failureCode,
                locked
                    ? "The account is locked."
                    : "The authenticated operator is no longer eligible.",
                401);
        }

        AuthProviderRecord? provider = await _providers.GetIncludingDeactivatedByIdAsync(
            operatorSession.CustomerId,
            operatorSession.ProviderId,
            cancellationToken);

        if (provider is null)
        {
            await AuditCurrentUserFailedAsync(
                operatorSession,
                AuthErrorCodes.ProviderNotFound,
                now,
                cancellationToken);
            return Fail<AuthUserResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be found.",
                404);
        }

        if (provider.IsDeactivated || operatorAccount.IsProviderUnlinkedOrIneligible)
        {
            await _operatorSessions.RevokeByProviderAndCustomerAsync(
                provider.Id,
                provider.CustomerId,
                "provider_deactivated",
                cancellationToken);

            await AuditCurrentUserFailedAsync(
                operatorSession,
                AuthErrorCodes.ProviderDeactivated,
                now,
                cancellationToken);
            return ProviderDeactivated<AuthUserResponse>();
        }

        AuthUserResponse response = await MapUserAsync(
            provider,
            operatorAccount.Id,
            issuedSession: null,
            activeSession: operatorSession,
            cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.CurrentUserSucceeded,
                OccurredAt = now,
                OperatorId = operatorSession.OperatorId,
                ProviderId = operatorSession.ProviderId,
                CustomerId = operatorSession.CustomerId,
                DeviceId = operatorSession.DeviceId.ToString("D"),
                SessionId = operatorSession.SessionId.ToString("D"),
                Succeeded = true
            },
            cancellationToken);

        return ServiceResponse.Success(response, 200);
    }

    public async Task<ServiceResponse<ClinicsResponse>> ListClinicsAsync(
        ClaimsPrincipal principal,
        string? deviceId,
        CancellationToken cancellationToken)
    {
        _ = deviceId;

        if (!TryResolveDeviceContext(principal, out DeviceAuthContext? deviceSession) ||
            deviceSession is null)
        {
            return Fail<ClinicsResponse>(
                AuthErrorCodes.DeviceSessionRequired,
                "A device session is required.",
                401);
        }

        OperatorAuthContext? providerSession = _authContext.Operator;
        if (providerSession is null)
        {
            return await ListClinicsForDeviceAsync(
                deviceSession.CustomerId,
                deviceSession.DeviceId,
                cancellationToken);
        }

        AuthProviderRecord? provider = await _providers.GetIncludingDeactivatedByIdAsync(
            providerSession.CustomerId,
            providerSession.ProviderId,
            cancellationToken);

        if (provider is null)
        {
            return Fail<ClinicsResponse>(
                AuthErrorCodes.ProviderNotFound,
                "The current provider could not be found.",
                404);
        }

        if (provider.IsDeactivated)
        {
            await _operatorSessions.RevokeByProviderAndCustomerAsync(
                provider.Id,
                provider.CustomerId,
                "provider_deactivated",
                cancellationToken);

            return ProviderDeactivated<ClinicsResponse>();
        }

        IReadOnlyList<ProviderClinicMembershipRecord> memberships =
            await _memberships.ListForProviderAsync(
                providerSession.CustomerId,
                providerSession.ProviderId,
                cancellationToken);

        IReadOnlyList<DevicePairingRecord> pairings =
            await _devicePairings.ListByDeviceIdAsync(deviceSession.DeviceId, cancellationToken);
        HashSet<Guid> pairedCustomerIds =
        [
            .. pairings
                .Where(item => item.CustomerId is not null && item.PairedAt is not null)
                .Select(item => item.CustomerId!.Value)
        ];

        List<ClinicMembershipResponse> clinics = memberships
            .Where(item => pairedCustomerIds.Contains(item.CustomerId))
            .Select(MapMembership)
            .ToList();

        return ServiceResponse.Success(
            new ClinicsResponse
            {
                ActiveCustomerId = deviceSession.CustomerId.ToString(),
                Clinics = clinics
            },
            200);
    }

    public async Task<ServiceResponse<SwitchClinicResponse>> SwitchClinicAsync(
        ClaimsPrincipal principal,
        SwitchClinicRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (!TryResolveDeviceContext(principal, out DeviceAuthContext? deviceSession) ||
            deviceSession is null)
        {
            await AuditSwitchFailedAsync(
                fromCustomerId: null,
                toCustomerId: null,
                deviceId: NormalizeDeviceId(request.DeviceId),
                AuthErrorCodes.DeviceSessionRequired,
                now,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceSessionRequired,
                "A device session is required.",
                401);
        }

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId))
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                toCustomerId: null,
                deviceSession.DeviceId.ToString("D"),
                AuthErrorCodes.ClinicSwitchForbidden,
                now,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicSwitchForbidden,
                "customer_id must be a valid non-empty GUID.",
                422);
        }

        Guid targetCustomerId = Guid.Parse(request.CustomerId!);
        string? requestDeviceText = NormalizeDeviceId(request.DeviceId);
        string normalizedDeviceId = deviceSession.DeviceId.ToString("D");

        if (!Guid.TryParse(requestDeviceText, out Guid requestDeviceId) ||
            requestDeviceId != deviceSession.DeviceId)
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.DeviceSessionMismatch,
                now,
                cancellationToken);
            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceSessionMismatch,
                "The device session does not match this clinic switch.",
                403);
        }

        (DevicePairingRecord? targetPairing, ServiceResponse<SwitchClinicResponse>? pairingFailure) =
            await EnsureDevicePairedAsync<SwitchClinicResponse>(
                deviceSession.DeviceId,
                targetCustomerId,
                expectedRegistrationId: null,
                now,
                cancellationToken);
        if (pairingFailure is not null || targetPairing is null || string.IsNullOrWhiteSpace(targetPairing.ProductId))
        {
            string errorCode = pairingFailure?.Errors?[0].Code ?? AuthErrorCodes.DeviceNotPaired;
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                errorCode,
                now,
                cancellationToken);
            return pairingFailure ?? Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401);
        }

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.ClinicSwitchForbidden,
                now,
                cancellationToken);

            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicSwitchForbidden,
                "Target clinic refresh_token is required; cross-registration credential issuance is forbidden.",
                403);
        }

        string candidateRefreshToken = request.RefreshToken.Trim();
        SessionRefreshIdentity? inspected = await _sessionRefresh.InspectAsync(
            candidateRefreshToken,
            cancellationToken);

        if (inspected is not null &&
            (!string.Equals(inspected.TokenKind, AuthTokenKinds.DeviceRefresh, StringComparison.Ordinal) ||
             inspected.RegistrationId != targetPairing.Id ||
             inspected.CustomerId != targetCustomerId ||
             inspected.DeviceId != deviceSession.DeviceId))
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.ClinicSwitchForbidden,
                now,
                cancellationToken);

            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.ClinicSwitchForbidden,
                "The supplied refresh_token does not belong to the target clinic registration.",
                403);
        }

        SessionRefreshInspection rotated = await _sessionRefresh.RotateAsync(
            candidateRefreshToken,
            cancellationToken);

        if (rotated.Status == SessionRefreshStatus.ReuseDetected)
        {
            await _audit.RecordAsync(
                new AuthAuditEvent
                {
                    EventType = AuthAuditEventType.RefreshReuseDetected,
                    OccurredAt = now,
                    CustomerId = rotated.Identity?.CustomerId ?? targetCustomerId,
                    DeviceId = normalizedDeviceId,
                    SessionId = rotated.Identity?.SessionId.ToString("D"),
                    Succeeded = false,
                    FailureReason = AuthErrorCodes.RefreshTokenReuseDetected
                },
                cancellationToken);

            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.RefreshTokenReuseDetected,
                now,
                cancellationToken);

            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.RefreshTokenReuseDetected,
                "Refresh token reuse detected. The session has been revoked.",
                401);
        }

        if (rotated.Status == SessionRefreshStatus.Revoked)
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.SessionRevoked,
                now,
                cancellationToken);

            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.SessionRevoked,
                "The target clinic session has been revoked.",
                401);
        }

        if (rotated.Status == SessionRefreshStatus.Expired)
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.RefreshTokenExpired,
                now,
                cancellationToken);

            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.RefreshTokenExpired,
                "The target clinic refresh token has expired.",
                401);
        }

        if (rotated.Status == SessionRefreshStatus.DeviceLocked)
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.DeviceLocked,
                now,
                cancellationToken);

            return Fail<SwitchClinicResponse>(
                AuthErrorCodes.DeviceLocked,
                "The device is locked.",
                401);
        }

        if (rotated.Status != SessionRefreshStatus.Rotated ||
            rotated.Identity is null ||
            rotated.Identity.RegistrationId != targetPairing.Id ||
            rotated.Identity.CustomerId != targetCustomerId ||
            rotated.Identity.DeviceId != deviceSession.DeviceId ||
            string.IsNullOrWhiteSpace(rotated.AccessToken) ||
            string.IsNullOrWhiteSpace(rotated.RefreshToken) ||
            rotated.AccessExpiresAt is null)
        {
            await AuditSwitchFailedAsync(
                deviceSession.CustomerId,
                targetCustomerId,
                normalizedDeviceId,
                AuthErrorCodes.InvalidRefreshToken,
                now,
                cancellationToken);

            return InvalidRefreshToken<SwitchClinicResponse>();
        }

        await AuditSwitchSucceededAsync(
            deviceSession.CustomerId,
            targetCustomerId,
            normalizedDeviceId,
            rotated.Identity.SessionId,
            now,
            cancellationToken);

        return ServiceResponse.Success(
            new SwitchClinicResponse
            {
                AccessToken = rotated.AccessToken,
                RefreshToken = rotated.RefreshToken,
                ExpiresAt = rotated.AccessExpiresAt.Value
            },
            200);
    }

    public async Task<ServiceResponse<object?>> UnpairClinicAsync(
        ClaimsPrincipal principal,
        UnpairClinicRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (!TryResolveDeviceContext(principal, out DeviceAuthContext? deviceSession) ||
            deviceSession is null)
        {
            await AuditUnpairFailedAsync(
                customerId: null,
                request.DeviceId,
                AuthErrorCodes.DeviceSessionRequired,
                now,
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

        Guid targetCustomerId = Guid.Parse(request.CustomerId!);
        Guid requestDeviceId = Guid.Parse(request.DeviceId!);

        if (requestDeviceId != deviceSession.DeviceId)
        {
            await AuditUnpairFailedAsync(
                targetCustomerId,
                request.DeviceId,
                AuthErrorCodes.DeviceSessionMismatch,
                now,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.DeviceSessionMismatch,
                "The device session does not match this clinic removal.",
                403);
        }

        if (targetCustomerId != deviceSession.CustomerId)
        {
            (_, ServiceResponse<object?>? foreignPairing) = await EnsureDevicePairedAsync<object?>(
                deviceSession.DeviceId,
                targetCustomerId,
                expectedRegistrationId: null,
                now,
                cancellationToken);
            if (foreignPairing is not null)
            {
                await AuditUnpairFailedAsync(
                    targetCustomerId,
                    deviceSession.DeviceId.ToString("D"),
                    foreignPairing.Errors![0].Code,
                    now,
                    cancellationToken);
                return foreignPairing;
            }

            await AuditUnpairFailedAsync(
                targetCustomerId,
                deviceSession.DeviceId.ToString("D"),
                AuthErrorCodes.DeviceNotPaired,
                now,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401);
        }

        (DevicePairingRecord? pairing, ServiceResponse<object?>? pairingFailure) =
            await EnsureDevicePairedAsync<object?>(
                deviceSession.DeviceId,
                targetCustomerId,
                deviceSession.RegistrationId,
                now,
                cancellationToken);
        if (pairingFailure is not null || pairing is null)
        {
            string code = pairingFailure?.Errors?[0].Code ?? AuthErrorCodes.DeviceNotPaired;
            if (code == AuthErrorCodes.DeviceNotPaired)
            {
                await AuditUnpairFailedAsync(
                    targetCustomerId,
                    deviceSession.DeviceId.ToString("D"),
                    AuthErrorCodes.ClinicNotPairedOnDevice,
                    now,
                    cancellationToken);
                return Fail<object?>(
                    AuthErrorCodes.ClinicNotPairedOnDevice,
                    "This device is not paired to the requested clinic.",
                    404);
            }

            await AuditUnpairFailedAsync(
                targetCustomerId,
                deviceSession.DeviceId.ToString("D"),
                code,
                now,
                cancellationToken);
            return pairingFailure!;
        }

        // Deleting the pairing removes every device session, provider session, refresh token and
        // recovery credential of the registration in one statement (FK cascade), so unpair is atomic.
        bool removed = await _devicePairings.RemoveByDeviceAndCustomerAsync(
            deviceSession.DeviceId,
            targetCustomerId,
            cancellationToken);

        if (!removed)
        {
            await AuditUnpairFailedAsync(
                targetCustomerId,
                deviceSession.DeviceId.ToString("D"),
                AuthErrorCodes.ClinicNotPairedOnDevice,
                now,
                cancellationToken);
            return Fail<object?>(
                AuthErrorCodes.ClinicNotPairedOnDevice,
                "This device is not paired to the requested clinic.",
                404);
        }

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicRemoved,
                OccurredAt = now,
                OperatorId = _authContext.Operator?.OperatorId,
                ProviderId = _authContext.Operator?.ProviderId,
                CustomerId = targetCustomerId,
                FromCustomerId = deviceSession.CustomerId,
                DeviceId = deviceSession.DeviceId.ToString("D"),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["was_active"] = (targetCustomerId == deviceSession.CustomerId).ToString()
                }
            },
            cancellationToken);

        return ServiceResponse.Success<object?>(null, 204);
    }

    private async Task<(DevicePairingRecord? Pairing, ServiceResponse<T>? Failure)> EnsureDevicePairedAsync<T>(
        Guid deviceId,
        Guid customerId,
        Guid? expectedRegistrationId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (deviceId == Guid.Empty)
        {
            return (null, Fail<T>(
                AuthErrorCodes.DeviceNotPaired,
                "device_id must be a valid GUID.",
                401));
        }

        DevicePairingRecord? pairing = await _devicePairings.GetByDeviceAndCustomerAsync(
            deviceId,
            customerId,
            cancellationToken);

        if (pairing is null || pairing.PairedAt is null)
        {
            return (null, Fail<T>(
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401));
        }

        if (expectedRegistrationId is Guid regId && regId != Guid.Empty && pairing.Id != regId)
        {
            return (null, Fail<T>(
                AuthErrorCodes.DeviceNotPaired,
                "The device registration does not match this clinic.",
                401));
        }

        if (pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now))
        {
            return (null, Fail<T>(
                AuthErrorCodes.DeviceLocked,
                "The device is locked.",
                401));
        }

        return (pairing, null);
    }

    private bool TryResolveDeviceContext(
        ClaimsPrincipal principal,
        out DeviceAuthContext? context)
    {
        if (_authContext.Device is not null)
        {
            context = _authContext.Device;
            return true;
        }

        context = null;
        if (principal.Identity?.IsAuthenticated != true)
            return false;

        if (!string.Equals(
                principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value,
                AuthTokenKinds.Device,
                StringComparison.Ordinal))
        {
            return false;
        }

        string? sessionText = principal.FindFirst(SecurityClaimTypes.SessionId)?.Value;
        string? regText = principal.FindFirst(SecurityClaimTypes.RegistrationId)?.Value;
        string? customerText = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        string? productId = principal.FindFirst(SecurityClaimTypes.ProductId)?.Value;
        string? deviceText = principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value;

        if (!Guid.TryParse(sessionText, out Guid sessionId) || sessionId == Guid.Empty ||
            !Guid.TryParse(regText, out Guid registrationId) || registrationId == Guid.Empty ||
            !Guid.TryParse(customerText, out Guid customerId) || customerId == Guid.Empty ||
            string.IsNullOrWhiteSpace(productId) ||
            !Guid.TryParse(deviceText, out Guid deviceId) || deviceId == Guid.Empty)
        {
            return false;
        }

        context = new DeviceAuthContext(
            sessionId,
            registrationId,
            customerId,
            productId.Trim(),
            deviceId,
            DateTimeOffset.MaxValue);
        return true;
    }

    private async Task<AuthUserResponse> MapUserAsync(
        AuthProviderRecord provider,
        Guid operatorId,
        IssuedOperatorSession? issuedSession,
        OperatorAuthContext? activeSession,
        CancellationToken cancellationToken)
    {
        string? currencySymbol = await _customerDefaultCurrencies.GetDefaultCurrencySymbolAsync(
            provider.CustomerId,
            cancellationToken);

        return AuthUserMapper.Map(provider, operatorId, currencySymbol, issuedSession, activeSession);
    }

    private Task AuditSwitchSucceededAsync(
        Guid fromCustomerId,
        Guid toCustomerId,
        string? deviceId,
        Guid sessionId,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicSwitchSucceeded,
                OccurredAt = occurredAt,
                OperatorId = _authContext.Operator?.OperatorId,
                ProviderId = _authContext.Operator?.ProviderId,
                FromCustomerId = fromCustomerId,
                ToCustomerId = toCustomerId,
                CustomerId = toCustomerId,
                DeviceId = deviceId,
                SessionId = sessionId.ToString("D"),
                Succeeded = true
            },
            cancellationToken);

    private Task AuditSwitchFailedAsync(
        Guid? fromCustomerId,
        Guid? toCustomerId,
        string? deviceId,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicSwitchFailed,
                OccurredAt = occurredAt,
                OperatorId = _authContext.Operator?.OperatorId,
                ProviderId = _authContext.Operator?.ProviderId,
                FromCustomerId = fromCustomerId,
                ToCustomerId = toCustomerId,
                CustomerId = toCustomerId ?? fromCustomerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private async Task<ServiceResponse<AuthUserResponse>?> RejectIfLoginNoLongerAllowedAsync(
        AuthOperatorRecord? operatorAccount,
        string password,
        Guid? customerId,
        string? deviceId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (operatorAccount is null ||
            OperatorAuthentication.IsDisabled(operatorAccount) ||
            OperatorAuthentication.IsExpired(operatorAccount, now) ||
            !_passwordProtector.VerifyPlaintext(password, operatorAccount.Password))
        {
            if (operatorAccount is not null)
            {
                await _operatorSessions.RevokeByOperatorAndCustomerAsync(
                    operatorAccount.Id,
                    operatorAccount.CustomerId,
                    "operator_ineligible",
                    cancellationToken);
            }

            await AuditLoginFailedAsync(
                customerId,
                operatorAccount?.Id,
                operatorAccount?.ProviderId,
                deviceId,
                AuthErrorCodes.InvalidCredentials,
                now,
                cancellationToken);
            return InvalidCredentials<AuthUserResponse>();
        }

        if (operatorAccount.IsProviderUnlinkedOrIneligible ||
            string.IsNullOrWhiteSpace(operatorAccount.ProviderId))
        {
            await _operatorSessions.RevokeByOperatorAndCustomerAsync(
                operatorAccount.Id,
                operatorAccount.CustomerId,
                "provider_deactivated",
                cancellationToken);

            await AuditLoginFailedAsync(
                customerId,
                operatorAccount.Id,
                operatorAccount.ProviderId,
                deviceId,
                AuthErrorCodes.ProviderDeactivated,
                now,
                cancellationToken);
            return ProviderDeactivated<AuthUserResponse>();
        }

        if (OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now))
        {
            await AuditAccountLockedAsync(operatorAccount, deviceId, now, cancellationToken);
            return AccountLocked<AuthUserResponse>();
        }

        return null;
    }

    private async Task<ServiceResponse<AuthUserResponse>> FailLoginAfterUnsuccessfulIssuanceAsync(
        AuthOperatorRecord operatorAccount,
        string providerId,
        string password,
        Guid? customerId,
        string? deviceId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        AuthOperatorRecord? latest = await _operators.GetByIdAsync(
            operatorAccount.CustomerId,
            operatorAccount.Id,
            cancellationToken);
        ServiceResponse<AuthUserResponse>? ineligible = await RejectIfLoginNoLongerAllowedAsync(
            latest,
            password,
            customerId,
            deviceId,
            now,
            cancellationToken);
        if (ineligible is not null)
            return ineligible;

        await AuditLoginFailedAsync(
            customerId,
            operatorAccount.Id,
            providerId,
            deviceId,
            AuthErrorCodes.SessionRevoked,
            now,
            cancellationToken);
        return Fail<AuthUserResponse>(
            AuthErrorCodes.SessionRevoked,
            "The device session is no longer active.",
            401);
    }

    private Task AuditCurrentUserFailedAsync(
        OperatorAuthContext operatorSession,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.CurrentUserFailed,
                OccurredAt = occurredAt,
                OperatorId = operatorSession.OperatorId == Guid.Empty ? null : operatorSession.OperatorId,
                ProviderId = operatorSession.ProviderId,
                CustomerId = operatorSession.CustomerId,
                DeviceId = operatorSession.DeviceId.ToString("D"),
                SessionId = operatorSession.SessionId.ToString("D"),
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private Task AuditLoginFailedAsync(
        Guid? customerId,
        Guid? operatorId,
        string? providerId,
        string? deviceId,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.LoginFailed,
                OccurredAt = occurredAt,
                OperatorId = operatorId,
                ProviderId = providerId,
                CustomerId = customerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private Task AuditAccountLockedAsync(
        AuthOperatorRecord operatorAccount,
        string? deviceId,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.AccountLocked,
                OccurredAt = occurredAt,
                OperatorId = operatorAccount.Id,
                ProviderId = operatorAccount.ProviderId,
                CustomerId = operatorAccount.CustomerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = AuthErrorCodes.AccountLocked
            },
            cancellationToken);

    private Task AuditRefreshFailedAsync(
        string? deviceId,
        Guid? customerId,
        string? sessionId,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.RefreshFailed,
                OccurredAt = occurredAt,
                CustomerId = customerId,
                DeviceId = deviceId,
                SessionId = sessionId,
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
                IsActive = true
            })
            .OrderBy(item => item.CustomerId, StringComparer.Ordinal)
            .ToList();

        return ServiceResponse.Success(
            new ClinicsResponse
            {
                ActiveCustomerId = sessionCustomerId.ToString(),
                Clinics = clinics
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

    private Task AuditUnpairFailedAsync(
        Guid? customerId,
        string? deviceId,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.ClinicUnpairFailed,
                OccurredAt = occurredAt,
                OperatorId = _authContext.Operator?.OperatorId,
                ProviderId = _authContext.Operator?.ProviderId,
                CustomerId = customerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private static string? NormalizeDeviceId(string? deviceId) =>
        string.IsNullOrWhiteSpace(deviceId) ? null : deviceId.Trim();

    private static ServiceResponse<T> InvalidCredentials<T>() =>
        Fail<T>(AuthErrorCodes.InvalidCredentials, "Invalid username or password.", 401);

    private static ServiceResponse<T> ProviderDeactivated<T>() =>
        Fail<T>(AuthErrorCodes.ProviderDeactivated, "The provider account is deactivated.", 401);

    private static ServiceResponse<T> AccountLocked<T>() =>
        Fail<T>(AuthErrorCodes.AccountLocked, "The account is locked.", 401);

    private static ServiceResponse<T> InvalidRefreshToken<T>() =>
        Fail<T>(AuthErrorCodes.InvalidRefreshToken, "The refresh token is invalid.", 401);

    private static ServiceResponse<T> Fail<T>(string code, string message, int statusCode) =>
        ServiceResponse.Fail<T>(
            [new ResponseError { Code = code, Message = message }],
            statusCode);
}
