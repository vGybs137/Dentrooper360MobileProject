using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Tokens;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Security.Sessions;

public sealed class OperatorSessionService : IOperatorSessionService
{
    private readonly IOperatorSessionRepository _repository;
    private readonly IAuthOperatorRepository _operators;
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _timeProvider;

    public OperatorSessionService(
        IOperatorSessionRepository repository,
        IAuthOperatorRepository operators,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _operators = operators;
        _jwt = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public Task<IssuedOperatorSession?> IssueAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
        CancellationToken cancellationToken) =>
        IssueCoreAsync(
            providerId,
            customerId,
            devicePairingId,
            deviceId,
            deviceSessionId,
            operatorId,
            expectedPasswordHash: null,
            completeLogin: false,
            cancellationToken);

    public Task<IssuedOperatorSession?> IssueAndCompleteLoginAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
        string expectedPasswordHash,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedPasswordHash);
        return IssueCoreAsync(
            providerId,
            customerId,
            devicePairingId,
            deviceId,
            deviceSessionId,
            operatorId,
            expectedPasswordHash,
            completeLogin: true,
            cancellationToken);
    }

    public async Task<OperatorSessionValidationResult> ValidateAndTouchAsync(
        string? rawCredential,
        DeviceAuthContext deviceContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceContext);

        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawCredential))
        {
            return InvalidResult();
        }

        string credentialHash = RefreshTokenGenerator.HashToken(rawCredential!);
        OperatorSessionRecord? session = await _repository.GetByCredentialHashAsync(
            credentialHash,
            cancellationToken);

        if (session is null)
            return InvalidResult();

        if (session.RevokedAt is not null)
        {
            return FailedResult(
                OperatorSessionValidationStatus.Revoked,
                session);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (session.ExpiresAt <= now || session.AbsoluteExpiresAt <= now)
        {
            return FailedResult(
                OperatorSessionValidationStatus.Expired,
                session);
        }

        if (session.CustomerId != deviceContext.CustomerId ||
            session.DevicePairingId != deviceContext.RegistrationId ||
            session.DeviceId != deviceContext.DeviceId)
        {
            return FailedResult(
                OperatorSessionValidationStatus.BindingMismatch,
                session);
        }

        if (session.OperatorId == Guid.Empty)
        {
            await _repository.RevokeByIdAsync(
                session.Id,
                now,
                "operator_identity_missing",
                cancellationToken);

            return FailedResult(
                OperatorSessionValidationStatus.Invalid,
                session);
        }

        AuthOperatorRecord? operatorAccount = await _operators.GetEligibilityByIdAsync(
            session.CustomerId,
            session.OperatorId,
            cancellationToken);

        OperatorSessionValidationResult? eligibilityFailure = await RejectIfOperatorNoLongerEligibleAsync(
            session,
            operatorAccount,
            now,
            cancellationToken);
        if (eligibilityFailure is not null)
            return eligibilityFailure;

        DateTimeOffset candidateExpiresAt = now.AddDays(_jwt.ProviderSessionInactivityDays);
        DateTimeOffset newExpiresAt = candidateExpiresAt <= session.AbsoluteExpiresAt
            ? candidateExpiresAt
            : session.AbsoluteExpiresAt;

        OperatorSessionRecord? updated = await _repository.TouchActivityAsync(
            session.Id,
            now,
            newExpiresAt,
            cancellationToken);

        if (updated is null)
        {
            OperatorSessionRecord? reloaded = await _repository.GetByIdAsync(session.Id, cancellationToken);
            OperatorSessionValidationStatus status = reloaded?.RevokedAt is not null
                ? OperatorSessionValidationStatus.Revoked
                : OperatorSessionValidationStatus.Expired;

            return FailedResult(status, reloaded ?? session);
        }

        AuthOperatorRecord? afterTouch = await _operators.GetEligibilityByIdAsync(
            updated.CustomerId,
            updated.OperatorId,
            cancellationToken);
        OperatorSessionValidationResult? staleFailure = await RejectIfOperatorNoLongerEligibleAsync(
            updated,
            afterTouch,
            _timeProvider.GetUtcNow(),
            cancellationToken);
        if (staleFailure is not null)
            return staleFailure;

        OperatorSessionRecord? confirmed = await _repository.GetByIdAsync(updated.Id, cancellationToken);
        if (confirmed is null)
        {
            return FailedResult(OperatorSessionValidationStatus.Revoked, updated);
        }

        return FinalizeValidation(confirmed, deviceContext);
    }

    public Task<OperatorSessionRecord?> RevokeByCredentialAsync(
        string? rawCredential,
        string reason,
        CancellationToken cancellationToken)
    {
        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawCredential))
            return Task.FromResult<OperatorSessionRecord?>(null);

        string credentialHash = RefreshTokenGenerator.HashToken(rawCredential!);
        return _repository.RevokeByCredentialHashAsync(
            credentialHash,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }

    public Task<bool> RevokeByIdAsync(
        Guid sessionId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (sessionId == Guid.Empty)
            return Task.FromResult(false);

        return _repository.RevokeByIdAsync(
            sessionId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }

    public Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (devicePairingId == Guid.Empty)
            return Task.FromResult(0);

        return _repository.RevokeByRegistrationAsync(
            devicePairingId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }

    public Task<int> RevokeByProviderAndCustomerAsync(
        string providerId,
        Guid customerId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(providerId) || customerId == Guid.Empty)
            return Task.FromResult(0);

        return _repository.RevokeByProviderAndCustomerAsync(
            providerId.Trim(),
            customerId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }

    public Task<int> RevokeByOperatorAndCustomerAsync(
        Guid operatorId,
        Guid customerId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (operatorId == Guid.Empty || customerId == Guid.Empty)
            return Task.FromResult(0);

        return _repository.RevokeByOperatorAndCustomerAsync(
            operatorId,
            customerId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }

    private async Task<IssuedOperatorSession?> IssueCoreAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
        string? expectedPasswordHash,
        bool completeLogin,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId must not be empty.", nameof(customerId));
        if (devicePairingId == Guid.Empty)
            throw new ArgumentException("DevicePairingId must not be empty.", nameof(devicePairingId));
        if (deviceId == Guid.Empty)
            throw new ArgumentException("DeviceId must not be empty.", nameof(deviceId));
        if (deviceSessionId == Guid.Empty)
            throw new ArgumentException("DeviceSessionId must not be empty.", nameof(deviceSessionId));
        if (operatorId == Guid.Empty)
            throw new ArgumentException("OperatorId must not be empty.", nameof(operatorId));

        AuthOperatorRecord? operatorAccount = await _operators.GetEligibilityByIdAsync(
            customerId,
            operatorId,
            cancellationToken);
        if (!IsEligibleForSession(operatorAccount, providerId, _timeProvider.GetUtcNow()))
            return null;

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset absoluteExpiresAt = now.AddDays(_jwt.ProviderSessionAbsoluteLifetimeDays);
        DateTimeOffset slidingExpiresAt = now.AddDays(_jwt.ProviderSessionInactivityDays);
        DateTimeOffset expiresAt = slidingExpiresAt <= absoluteExpiresAt
            ? slidingExpiresAt
            : absoluteExpiresAt;

        string rawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string credentialHash = RefreshTokenGenerator.HashToken(rawToken);
        Guid sessionId = Guid.NewGuid();

        OperatorSessionRecord record = new()
        {
            Id = sessionId,
            CustomerId = customerId,
            OperatorId = operatorId,
            ProviderId = providerId.Trim(),
            DevicePairingId = devicePairingId,
            DeviceId = deviceId,
            CredentialHash = credentialHash,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = expiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt
        };

        bool added = completeLogin
            ? await _repository.AddForActiveDeviceSessionAndRecordLoginSuccessAsync(
                record,
                deviceSessionId,
                expectedPasswordHash!,
                now,
                cancellationToken)
            : await _repository.AddForActiveDeviceSessionAsync(
                record,
                deviceSessionId,
                now,
                cancellationToken);
        if (!added)
            return null;

        return new IssuedOperatorSession
        {
            SessionId = sessionId,
            RawToken = rawToken,
            ExpiresAt = expiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt
        };
    }

    private async Task<OperatorSessionValidationResult?> RejectIfOperatorNoLongerEligibleAsync(
        OperatorSessionRecord session,
        AuthOperatorRecord? operatorAccount,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (operatorAccount is null ||
            OperatorAuthentication.IsDisabled(operatorAccount) ||
            OperatorAuthentication.IsExpired(operatorAccount, now) ||
            operatorAccount.IsProviderUnlinkedOrIneligible ||
            !string.Equals(operatorAccount.ProviderId, session.ProviderId, StringComparison.Ordinal))
        {
            await _repository.RevokeByOperatorAndCustomerAsync(
                session.OperatorId,
                session.CustomerId,
                now,
                "operator_ineligible",
                cancellationToken);

            return FailedResult(
                operatorAccount?.IsProviderUnlinkedOrIneligible == true
                    ? OperatorSessionValidationStatus.ProviderDeactivated
                    : OperatorSessionValidationStatus.Revoked,
                session);
        }

        if (OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now))
        {
            return FailedResult(
                OperatorSessionValidationStatus.OperatorLocked,
                session);
        }

        return null;
    }

    private static bool IsEligibleForSession(
        AuthOperatorRecord? operatorAccount,
        string providerId,
        DateTimeOffset now) =>
        operatorAccount is not null &&
        !operatorAccount.IsProviderUnlinkedOrIneligible &&
        string.Equals(operatorAccount.ProviderId, providerId.Trim(), StringComparison.Ordinal) &&
        !OperatorAuthentication.IsDisabled(operatorAccount) &&
        !OperatorAuthentication.IsExpired(operatorAccount, now) &&
        !OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now);

    /// <summary>
    /// Final request-authorization check against current server time, sliding and
    /// absolute expiry, revocation and required identity. A completed earlier check
    /// cannot authorize an already expired or revoked session.
    /// </summary>
    private OperatorSessionValidationResult FinalizeValidation(
        OperatorSessionRecord session,
        DeviceAuthContext deviceContext)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (session.RevokedAt is not null)
        {
            return FailedResult(OperatorSessionValidationStatus.Revoked, session);
        }

        if (session.ExpiresAt <= now || session.AbsoluteExpiresAt <= now)
        {
            return FailedResult(OperatorSessionValidationStatus.Expired, session);
        }

        if (session.OperatorId == Guid.Empty)
        {
            return FailedResult(OperatorSessionValidationStatus.Invalid, session);
        }

        if (session.CustomerId != deviceContext.CustomerId ||
            session.DevicePairingId != deviceContext.RegistrationId ||
            session.DeviceId != deviceContext.DeviceId)
        {
            return FailedResult(OperatorSessionValidationStatus.BindingMismatch, session);
        }

        return new OperatorSessionValidationResult
        {
            Status = OperatorSessionValidationStatus.Valid,
            SessionId = session.Id,
            OperatorId = session.OperatorId,
            ProviderId = session.ProviderId,
            Context = new OperatorAuthContext(
                session.Id,
                session.OperatorId,
                session.ProviderId,
                session.CustomerId,
                session.DevicePairingId,
                session.DeviceId,
                session.ExpiresAt,
                session.AbsoluteExpiresAt)
        };
    }

    private static OperatorSessionValidationResult InvalidResult() =>
        new()
        {
            Status = OperatorSessionValidationStatus.Invalid
        };

    private static OperatorSessionValidationResult FailedResult(
        OperatorSessionValidationStatus status,
        OperatorSessionRecord session) =>
        new()
        {
            Status = status,
            SessionId = session.Id,
            OperatorId = session.OperatorId == Guid.Empty ? null : session.OperatorId,
            ProviderId = session.ProviderId
        };
}
