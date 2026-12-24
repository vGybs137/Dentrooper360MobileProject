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
                ExpiresAt = session.ExpiresAt
            },
            200);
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
}
