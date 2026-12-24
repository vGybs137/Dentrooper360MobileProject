using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Pairing;

public sealed class DevicePairingService(
    IDevicePairingRepository pairings,
    ICrmCustomerValidationClient crm,
    ISessionRefreshTokenService sessionRefresh,
    IRegistrationRecoveryCredentialService recoveryCredentials,
    IAuthAuditService audit,
    TimeProvider timeProvider) : IDevicePairingService
{
    private readonly IDevicePairingRepository _pairings = pairings;
    private readonly ICrmCustomerValidationClient _crm = crm;
    private readonly ISessionRefreshTokenService _sessionRefresh = sessionRefresh;
    private readonly IRegistrationRecoveryCredentialService _recoveryCredentials = recoveryCredentials;
    private readonly IAuthAuditService _audit = audit;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<ServiceResponse<PairResponse>> PairAsync(
        PairRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (!GuidValidator.BeValidNonEmptyGuid(request.DeviceId) ||
            string.IsNullOrWhiteSpace(request.ProductId) ||
            string.IsNullOrWhiteSpace(request.DeviceName) ||
            string.IsNullOrWhiteSpace(request.Platform) ||
            string.IsNullOrWhiteSpace(request.Version))
        {
            await AuditFailureAsync(
                AuthAuditEventType.PairFailed,
                deviceId: request.DeviceId,
                customerId: null,
                failureReason: AuthErrorCodes.PairingFailed,
                now,
                cancellationToken);
            return PairingFailed();
        }

        Guid deviceId = Guid.Parse(request.DeviceId!);
        DevicePairingRecord incoming = CreateIncoming(request, deviceId);
        IReadOnlyList<DevicePairingRecord> devicePairings =
            await _pairings.ListByDeviceIdAsync(deviceId, cancellationToken);

        if (devicePairings.Any(pairing => IsCurrentlyLocked(pairing, now)))
        {
            await AuditFailureAsync(
                AuthAuditEventType.PairFailed,
                deviceId.ToString(),
                ParseOptionalCustomerId(request.CustomerId),
                AuthErrorCodes.DeviceLocked,
                now,
                cancellationToken);
            return DeviceLocked();
        }

        Guid? customerId = ParseOptionalCustomerId(request.CustomerId);
        if (customerId is null)
        {
            DevicePairingRecord failed = await _pairings.RecordFailureAsync(incoming, now, cancellationToken);
            string failureCode = IsCurrentlyLocked(failed, now)
                ? AuthErrorCodes.DeviceLocked
                : AuthErrorCodes.PairingFailed;
            await AuditFailureAsync(
                AuthAuditEventType.PairFailed,
                deviceId.ToString(),
                customerId: null,
                failureCode,
                now,
                cancellationToken);
            return IsCurrentlyLocked(failed, now) ? DeviceLocked() : PairingFailed();
        }

        string productId = request.ProductId.Trim();
        CrmCustomerValidationResult crmResult = await _crm.ValidateAsync(
            customerId.Value.ToString("D"),
            productId,
            cancellationToken);

        if (crmResult.IsUnavailable)
        {
            await AuditFailureAsync(
                AuthAuditEventType.PairFailed,
                deviceId.ToString(),
                customerId,
                AuthErrorCodes.CustomerValidationUnavailable,
                now,
                cancellationToken);
            return Fail(
                AuthErrorCodes.CustomerValidationUnavailable,
                "Customer validation is temporarily unavailable. Retry later.",
                503);
        }

        if (!crmResult.IsValid)
        {
            return await RecordBusinessFailureAsync(
                incoming,
                now,
                deviceId,
                customerId,
                AuthErrorCodes.CustomerInvalid,
                "The customer is not valid for this product.",
                403,
                cancellationToken);
        }

        DevicePairingRecord? existingForCustomer = await _pairings.GetByDeviceAndCustomerAsync(
            deviceId,
            customerId.Value,
            cancellationToken);

        int customersOnDevice = await _pairings.CountSuccessfulCustomersByDeviceAsync(
            deviceId,
            cancellationToken);
        bool isAdditionalClinic = existingForCustomer is null && customersOnDevice > 0;

        if (existingForCustomer is null &&
            customersOnDevice >= DevicePairingDefaults.MaxCustomersPerDevice)
        {
            return await RecordBusinessFailureAsync(
                incoming,
                now,
                deviceId,
                customerId,
                AuthErrorCodes.MaxCustomersReached,
                "This device has reached the maximum number of paired customers.",
                409,
                cancellationToken);
        }

        int pairedCount = await _pairings.CountSuccessfulByCustomerAsync(
            customerId.Value,
            deviceId,
            cancellationToken);
        if (pairedCount >= DevicePairingDefaults.MaxDevicesPerCustomer)
        {
            return await RecordBusinessFailureAsync(
                incoming,
                now,
                deviceId,
                customerId,
                AuthErrorCodes.MaxDevicesReached,
                "The maximum number of devices for this customer has been reached.",
                409,
                cancellationToken);
        }

        Guid deviceApiKey = Guid.NewGuid();
        string deviceApiKeyHash = ApiKeyHasher.Hash(deviceApiKey.ToString());
        string pairKind = isAdditionalClinic ? PairKinds.Additional : PairKinds.First;

        DevicePairingRecord saved = await _pairings.UpsertSuccessAsync(
            new DevicePairingRecord
            {
                Id = existingForCustomer?.Id ?? incoming.Id,
                CustomerId = customerId.Value,
                DeviceId = incoming.DeviceId,
                ProductId = productId,
                DeviceName = incoming.DeviceName,
                Platform = incoming.Platform,
                Version = incoming.Version,
                ApiKeyHash = deviceApiKeyHash,
                RegistrationKeyHash = null
            },
            now,
            cancellationToken);

        if (existingForCustomer is not null)
        {
            await _sessionRefresh.RevokeByRegistrationAsync(
                saved.Id,
                "repaired",
                cancellationToken);
        }

        IssuedRegistrationRecoveryCredential recoveryCredential =
            await _recoveryCredentials.IssueForRegistrationAsync(
                saved.Id,
                customerId.Value,
                productId,
                deviceId,
                cancellationToken);

        DeviceSessionTokens session = await _sessionRefresh.IssueDeviceSessionAsync(
            saved.Id,
            customerId.Value,
            productId,
            deviceId,
            cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = isAdditionalClinic
                    ? AuthAuditEventType.PairAdditionalClinic
                    : AuthAuditEventType.PairFirstClinic,
                OccurredAt = now,
                CustomerId = customerId.Value,
                DeviceId = deviceId.ToString(),
                SessionId = session.SessionId.ToString("D"),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["pair_kind"] = pairKind,
                    ["product_id"] = productId
                }
            },
            cancellationToken);

        return ServiceResponse.Success(
            new PairResponse
            {
                DeviceId = saved.DeviceId.ToString(),
                CustomerId = saved.CustomerId!.Value.ToString(),
                PairedAt = saved.PairedAt!.Value,
                PairKind = pairKind,
                DeviceApiKey = deviceApiKey.ToString(),
                AccessToken = session.AccessToken,
                RefreshToken = session.RefreshToken,
                ExpiresAt = session.ExpiresAt,
                RegistrationRecoveryToken = recoveryCredential.RawToken,
                RegistrationRecoveryExpiresAt = recoveryCredential.ExpiresAt
            },
            200);
    }

    public async Task<ServiceResponse<RecoverRegistrationResponse>> RecoverAsync(
        RecoverRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId) ||
            !GuidValidator.BeValidNonEmptyGuid(request.DeviceId) ||
            string.IsNullOrWhiteSpace(request.RecoveryToken))
        {
            await AuditFailureAsync(
                AuthAuditEventType.RegistrationRecoveryFailed,
                deviceId: request.DeviceId,
                customerId: ParseOptionalCustomerId(request.CustomerId),
                failureReason: AuthErrorCodes.InvalidRecoveryCredential,
                now,
                cancellationToken);

            return FailRecovery(
                AuthErrorCodes.InvalidRecoveryCredential,
                "The registration recovery credential is invalid.",
                401);
        }

        Guid customerId = Guid.Parse(request.CustomerId!);
        Guid deviceId = Guid.Parse(request.DeviceId!);

        RegistrationRecoverySessionResult recovered =
            await _recoveryCredentials.RecoverExpiredSessionAsync(
                customerId,
                deviceId,
                request.RecoveryToken.Trim(),
                cancellationToken);

        string auditDeviceId = (recovered.DeviceId ?? deviceId).ToString("D");
        Guid auditCustomerId = recovered.CustomerId ?? customerId;

        if (recovered.Status == RegistrationRecoveryRotationStatus.Rotated &&
            recovered.DeviceSession is not null &&
            recovered.RecoveryCredential is not null)
        {
            await _audit.RecordAsync(
                new AuthAuditEvent
                {
                    EventType = AuthAuditEventType.RegistrationRecoverySucceeded,
                    OccurredAt = now,
                    CustomerId = auditCustomerId,
                    DeviceId = auditDeviceId,
                    SessionId = recovered.DeviceSession.SessionId.ToString("D"),
                    Succeeded = true,
                    Metadata = recovered.ProductId is null
                        ? null
                        : new Dictionary<string, string>
                        {
                            ["product_id"] = recovered.ProductId
                        }
                },
                cancellationToken);

            return ServiceResponse.Success(
                new RecoverRegistrationResponse
                {
                    AccessToken = recovered.DeviceSession.AccessToken,
                    RefreshToken = recovered.DeviceSession.RefreshToken,
                    ExpiresAt = recovered.DeviceSession.ExpiresAt,
                    RegistrationRecoveryToken = recovered.RecoveryCredential.RawToken,
                    RegistrationRecoveryExpiresAt = recovered.RecoveryCredential.ExpiresAt
                },
                200);
        }

        if (recovered.Status == RegistrationRecoveryRotationStatus.ReuseDetected)
        {
            await AuditFailureAsync(
                AuthAuditEventType.RegistrationRecoveryReuseDetected,
                auditDeviceId,
                auditCustomerId,
                AuthErrorCodes.RecoveryCredentialReuseDetected,
                now,
                cancellationToken);

            return FailRecovery(
                AuthErrorCodes.RecoveryCredentialReuseDetected,
                "Registration recovery credential reuse detected. The registration credentials and sessions have been revoked.",
                401);
        }

        (string errorCode, string message, int statusCode) = recovered.Status switch
        {
            RegistrationRecoveryRotationStatus.Expired => (
                AuthErrorCodes.RecoveryCredentialExpired,
                "The registration recovery credential has expired.",
                401),
            RegistrationRecoveryRotationStatus.Revoked => (
                AuthErrorCodes.RecoveryCredentialRevoked,
                "The registration recovery credential has been revoked.",
                401),
            RegistrationRecoveryRotationStatus.SessionIntentionallyRevoked => (
                AuthErrorCodes.SessionRevoked,
                "Registration recovery cannot bypass an intentionally revoked session. Re-pairing is required.",
                401),
            RegistrationRecoveryRotationStatus.SessionNotExpired => (
                AuthErrorCodes.RecoverySessionNotExpired,
                "Registration recovery is permitted only when the device session has expired.",
                409),
            RegistrationRecoveryRotationStatus.BindingMismatch => (
                AuthErrorCodes.DeviceSessionMismatch,
                "The registration recovery credential does not match this clinic or device.",
                403),
            RegistrationRecoveryRotationStatus.DeviceLocked => (
                AuthErrorCodes.DeviceLocked,
                "The device is locked.",
                401),
            RegistrationRecoveryRotationStatus.DeviceNotPaired => (
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.",
                401),
            _ => (
                AuthErrorCodes.InvalidRecoveryCredential,
                "The registration recovery credential is invalid.",
                401)
        };

        await AuditFailureAsync(
            AuthAuditEventType.RegistrationRecoveryFailed,
            auditDeviceId,
            auditCustomerId,
            errorCode,
            now,
            cancellationToken);

        return FailRecovery(errorCode, message, statusCode);
    }

    private async Task<ServiceResponse<PairResponse>> RecordBusinessFailureAsync(
        DevicePairingRecord incoming,
        DateTimeOffset now,
        Guid deviceId,
        Guid? customerId,
        string code,
        string message,
        int statusCode,
        CancellationToken cancellationToken)
    {
        DevicePairingRecord failed = await _pairings.RecordFailureAsync(incoming, now, cancellationToken);
        string failureCode = IsCurrentlyLocked(failed, now) ? AuthErrorCodes.DeviceLocked : code;
        await AuditFailureAsync(
            AuthAuditEventType.PairFailed,
            deviceId.ToString(),
            customerId,
            failureCode,
            now,
            cancellationToken);

        return IsCurrentlyLocked(failed, now)
            ? DeviceLocked()
            : Fail(code, message, statusCode);
    }

    private Task AuditFailureAsync(
        AuthAuditEventType eventType,
        string? deviceId,
        Guid? customerId,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = eventType,
                OccurredAt = occurredAt,
                CustomerId = customerId,
                DeviceId = deviceId,
                Succeeded = false,
                FailureReason = failureReason
            },
            cancellationToken);

    private static DevicePairingRecord CreateIncoming(PairRequest request, Guid deviceId) =>
        new()
        {
            Id = Guid.NewGuid(),
            DeviceId = deviceId,
            ProductId = request.ProductId!.Trim(),
            DeviceName = request.DeviceName!.Trim(),
            Platform = request.Platform!.Trim(),
            Version = request.Version!.Trim(),
            ApiKeyHash = ApiKeyHasher.Hash(Guid.NewGuid().ToString()),
            RegistrationKeyHash = null
        };

    private static Guid? ParseOptionalCustomerId(string? customerId)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            return null;

        return GuidValidator.BeValidNonEmptyGuid(customerId) ? Guid.Parse(customerId) : null;
    }

    private static bool IsCurrentlyLocked(DevicePairingRecord pairing, DateTimeOffset now) =>
        pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now);

    private static ServiceResponse<PairResponse> PairingFailed() =>
        Fail(AuthErrorCodes.PairingFailed, "Device pairing verification failed.", 401);

    private static ServiceResponse<PairResponse> DeviceLocked() =>
        Fail(AuthErrorCodes.DeviceLocked, "The device is locked.", 401);

    private static ServiceResponse<PairResponse> Fail(string code, string message, int statusCode) =>
        ServiceResponse.Fail<PairResponse>(
            [new ResponseError { Code = code, Message = message }],
            statusCode);

    private static ServiceResponse<RecoverRegistrationResponse> FailRecovery(
        string code,
        string message,
        int statusCode) =>
        ServiceResponse.Fail<RecoverRegistrationResponse>(
            [new ResponseError { Code = code, Message = message }],
            statusCode);
}
