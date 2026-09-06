namespace Clinic.Application.Auth.Abstractions;

public interface IDevicePairingRepository
{
    Task<DevicePairingRecord?> GetByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken);

    Task<DevicePairingRecord?> GetByApiKeyHashAsync(string apiKeyHash, CancellationToken cancellationToken);

    Task<int> CountSuccessfulByCustomerAsync(
        Guid customerId,
        Guid? excludeDeviceId,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord> RecordFailureAsync(
        DevicePairingRecord pairing,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord> UpsertSuccessAsync(
        DevicePairingRecord pairing,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken);
}
