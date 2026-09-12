using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Security;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Auth.Services;

public sealed class DevicePairingService(IDevicePairingRepository pairings) : IDevicePairingService
{
    private readonly IDevicePairingRepository _pairings = pairings;

    public async Task<ServiceResponse<PairResponse>> PairAsync(
        PairRequest request,
        CancellationToken cancellationToken)
    {
        if (!GuidValidator.BeValidNonEmptyGuid(request.DeviceId) ||
            !GuidValidator.BeValidNonEmptyGuid(request.XApiKey) ||
            string.IsNullOrWhiteSpace(request.ProductId) ||
            string.IsNullOrWhiteSpace(request.DeviceName) ||
            string.IsNullOrWhiteSpace(request.Platform) ||
            string.IsNullOrWhiteSpace(request.Version))
        {
            return PairingFailed();
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid deviceId = Guid.Parse(request.DeviceId!);
        DevicePairingRecord incoming = CreateIncoming(request, deviceId);
        IReadOnlyList<DevicePairingRecord> devicePairings =
            await _pairings.ListByDeviceIdAsync(deviceId, cancellationToken);

        if (devicePairings.Any(pairing => IsCurrentlyLocked(pairing, now)))
            return DeviceLocked();

        Guid? customerId = ParseOptionalCustomerId(request.CustomerId);
        if (customerId is null)
        {
            DevicePairingRecord failed = await _pairings.RecordFailureAsync(incoming, now, cancellationToken);
            return IsCurrentlyLocked(failed, now) ? DeviceLocked() : PairingFailed();
        }

        DevicePairingRecord? byApiKey = await _pairings.GetByApiKeyHashAsync(incoming.ApiKeyHash, cancellationToken);
        if (byApiKey is not null && byApiKey.DeviceId != deviceId)
        {
            return await RecordBusinessFailureAsync(
                incoming,
                now,
                AuthErrorCodes.ApiKeyAlreadyInUse,
                "The API key is already registered to a different device.",
                cancellationToken);
        }

        DevicePairingRecord? existingForCustomer = await _pairings.GetByDeviceAndCustomerAsync(
            deviceId,
            customerId.Value,
            cancellationToken);

        if (existingForCustomer is null)
        {
            int customersOnDevice = await _pairings.CountSuccessfulCustomersByDeviceAsync(
                deviceId,
                cancellationToken);
            if (customersOnDevice >= DevicePairingDefaults.MaxCustomersPerDevice)
            {
                return await RecordBusinessFailureAsync(
                    incoming,
                    now,
                    AuthErrorCodes.MaxCustomersReached,
                    "This device has reached the maximum number of paired customers.",
                    cancellationToken);
            }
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
                AuthErrorCodes.MaxDevicesReached,
                "The maximum number of devices for this customer has been reached.",
                cancellationToken);
        }

        DevicePairingRecord saved = await _pairings.UpsertSuccessAsync(
            new DevicePairingRecord
            {
                Id = incoming.Id,
                CustomerId = customerId.Value,
                DeviceId = incoming.DeviceId,
                ProductId = incoming.ProductId,
                DeviceName = incoming.DeviceName,
                Platform = incoming.Platform,
                Version = incoming.Version,
                ApiKeyHash = incoming.ApiKeyHash
            },
            now,
            cancellationToken);

        return ServiceResponse.Success(
            new PairResponse
            {
                DeviceId = saved.DeviceId.ToString(),
                CustomerId = saved.CustomerId!.Value.ToString(),
                PairedAt = saved.PairedAt!.Value
            },
            200);
    }

    private async Task<ServiceResponse<PairResponse>> RecordBusinessFailureAsync(
        DevicePairingRecord incoming,
        DateTimeOffset now,
        string code,
        string message,
        CancellationToken cancellationToken)
    {
        DevicePairingRecord failed = await _pairings.RecordFailureAsync(incoming, now, cancellationToken);
        return IsCurrentlyLocked(failed, now)
            ? DeviceLocked()
            : Fail(code, message, 409);
    }

    private static DevicePairingRecord CreateIncoming(PairRequest request, Guid deviceId) =>
        new()
        {
            DeviceId = deviceId,
            ProductId = request.ProductId!.Trim(),
            DeviceName = request.DeviceName!.Trim(),
            Platform = request.Platform!.Trim(),
            Version = request.Version!.Trim(),
            ApiKeyHash = ApiKeyHasher.Hash(request.XApiKey!)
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
