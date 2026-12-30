using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Tokens;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Security.Sessions;

public sealed class ProviderSessionService : IProviderSessionService
{
    private readonly IProviderSessionRepository _repository;
    private readonly IAuthProviderRepository _providers;
    private readonly IAuthOperatorRepository _operators;
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _timeProvider;

    public ProviderSessionService(
        IProviderSessionRepository repository,
        IAuthProviderRepository providers,
        IAuthOperatorRepository operators,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _providers = providers;
        _operators = operators;
        _jwt = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<IssuedProviderSession?> IssueAsync(
        string providerId,
        Guid customerId,
        Guid devicePairingId,
        Guid deviceId,
        Guid deviceSessionId,
        Guid operatorId,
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

        AuthOperatorRecord? operatorAccount = await _operators.GetByIdAsync(
            customerId,
            operatorId,
            cancellationToken);
        if (operatorAccount is null ||
            operatorAccount.IsProviderUnlinkedOrIneligible ||
            !string.Equals(operatorAccount.ProviderId, providerId.Trim(), StringComparison.Ordinal) ||
            OperatorAuthentication.IsDisabled(operatorAccount) ||
            OperatorAuthentication.IsExpired(operatorAccount, _timeProvider.GetUtcNow()) ||
            OperatorAuthentication.IsCurrentlyLocked(operatorAccount, _timeProvider.GetUtcNow()))
        {
            return null;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset absoluteExpiresAt = now.AddDays(_jwt.ProviderSessionAbsoluteLifetimeDays);
        DateTimeOffset slidingExpiresAt = now.AddDays(_jwt.ProviderSessionInactivityDays);
        DateTimeOffset expiresAt = slidingExpiresAt <= absoluteExpiresAt
            ? slidingExpiresAt
            : absoluteExpiresAt;

        string rawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string credentialHash = RefreshTokenGenerator.HashToken(rawToken);
        Guid sessionId = Guid.NewGuid();

        ProviderSessionRecord record = new()
        {
            Id = sessionId,
            CustomerId = customerId,
            ProviderId = providerId.Trim(),
            OperatorId = operatorId,
            DevicePairingId = devicePairingId,
            DeviceId = deviceId,
            CredentialHash = credentialHash,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = expiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt
        };

        bool added = await _repository.AddForActiveDeviceSessionAsync(
            record,
            deviceSessionId,
            now,
            cancellationToken);
        if (!added)
            return null;

        return new IssuedProviderSession
        {
            SessionId = sessionId,
            RawToken = rawToken,
            ExpiresAt = expiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt
        };
    }

    public async Task<ProviderSessionValidationResult> ValidateAndTouchAsync(
        string? rawCredential,
        DeviceAuthContext deviceContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceContext);

        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawCredential))
        {
            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.Invalid
            };
        }

        string credentialHash = RefreshTokenGenerator.HashToken(rawCredential!);
        ProviderSessionRecord? session = await _repository.GetByCredentialHashAsync(
            credentialHash,
            cancellationToken);

        if (session is null)
        {
            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.Invalid
            };
        }

        if (session.RevokedAt is not null)
        {
            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.Revoked,
                SessionId = session.Id
            };
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (session.ExpiresAt <= now || session.AbsoluteExpiresAt <= now)
        {
            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.Expired,
                SessionId = session.Id
            };
        }

        if (session.CustomerId != deviceContext.CustomerId ||
            session.DevicePairingId != deviceContext.RegistrationId ||
            session.DeviceId != deviceContext.DeviceId)
        {
            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.BindingMismatch,
                SessionId = session.Id
            };
        }

        if (session.OperatorId is not Guid operatorId)
        {
            await _repository.RevokeByIdAsync(
                session.Id,
                now,
                "operator_identity_missing",
                cancellationToken);

            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.Invalid,
                SessionId = session.Id
            };
        }

        AuthOperatorRecord? operatorAccount = await _operators.GetByIdAsync(
            session.CustomerId,
            operatorId,
            cancellationToken);

        if (operatorAccount is null ||
            OperatorAuthentication.IsDisabled(operatorAccount) ||
            OperatorAuthentication.IsExpired(operatorAccount, now) ||
            operatorAccount.IsProviderUnlinkedOrIneligible ||
            !string.Equals(operatorAccount.ProviderId, session.ProviderId, StringComparison.Ordinal))
        {
            await _repository.RevokeByOperatorAndCustomerAsync(
                operatorId,
                session.CustomerId,
                now,
                "operator_ineligible",
                cancellationToken);

            AuthProviderRecord? linkedProvider = await _providers.GetIncludingDeactivatedByIdAsync(
                session.CustomerId,
                session.ProviderId,
                cancellationToken);

            return new ProviderSessionValidationResult
            {
                Status = linkedProvider is null || linkedProvider.IsDeactivated || operatorAccount?.IsProviderUnlinkedOrIneligible == true
                    ? ProviderSessionValidationStatus.ProviderDeactivated
                    : ProviderSessionValidationStatus.Revoked,
                SessionId = session.Id
            };
        }

        if (OperatorAuthentication.IsCurrentlyLocked(operatorAccount, now))
        {
            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.ProviderLocked,
                SessionId = session.Id
            };
        }

        AuthProviderRecord? provider = await _providers.GetIncludingDeactivatedByIdAsync(
            session.CustomerId,
            session.ProviderId,
            cancellationToken);

        if (provider is null || provider.IsDeactivated)
        {
            await _repository.RevokeByProviderAndCustomerAsync(
                session.ProviderId,
                session.CustomerId,
                now,
                "provider_deactivated",
                cancellationToken);

            return new ProviderSessionValidationResult
            {
                Status = ProviderSessionValidationStatus.ProviderDeactivated,
                SessionId = session.Id
            };
        }

        DateTimeOffset candidateExpiresAt = now.AddDays(_jwt.ProviderSessionInactivityDays);
        DateTimeOffset newExpiresAt = candidateExpiresAt <= session.AbsoluteExpiresAt
            ? candidateExpiresAt
            : session.AbsoluteExpiresAt;

        ProviderSessionRecord? updated = await _repository.TouchActivityAsync(
            session.Id,
            now,
            newExpiresAt,
            cancellationToken);

        if (updated is null)
        {
            ProviderSessionRecord? reloaded = await _repository.GetByIdAsync(session.Id, cancellationToken);
            ProviderSessionValidationStatus status = reloaded?.RevokedAt is not null
                ? ProviderSessionValidationStatus.Revoked
                : ProviderSessionValidationStatus.Expired;

            return new ProviderSessionValidationResult
            {
                Status = status,
                SessionId = session.Id
            };
        }

        return new ProviderSessionValidationResult
        {
            Status = ProviderSessionValidationStatus.Valid,
            SessionId = updated.Id,
            Context = new ProviderAuthContext(
                updated.Id,
                updated.ProviderId,
                updated.CustomerId,
                updated.DevicePairingId,
                updated.DeviceId,
                updated.ExpiresAt,
                updated.AbsoluteExpiresAt,
                updated.OperatorId)
        };
    }

    public Task<ProviderSessionRecord?> RevokeByCredentialAsync(
        string? rawCredential,
        string reason,
        CancellationToken cancellationToken)
    {
        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawCredential))
            return Task.FromResult<ProviderSessionRecord?>(null);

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
}
