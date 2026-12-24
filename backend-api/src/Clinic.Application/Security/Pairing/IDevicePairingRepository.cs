namespace Clinic.Application.Security.Pairing;

public interface IDevicePairingRepository
{
    Task<DevicePairingRecord?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<DevicePairingRecord>> ListByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord?> GetByDeviceAndCustomerAsync(
        Guid deviceId,
        Guid customerId,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord?> GetByApiKeyHashAsync(string apiKeyHash, CancellationToken cancellationToken);

    Task<DevicePairingRecord?> GetByRegistrationKeyHashAsync(
        string registrationKeyHash,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord?> GetByApiKeyHashAndCustomerAsync(
        string apiKeyHash,
        Guid customerId,
        CancellationToken cancellationToken);

    Task<int> CountSuccessfulByCustomerAsync(
        Guid customerId,
        Guid? excludeDeviceId,
        CancellationToken cancellationToken);

    Task<int> CountSuccessfulCustomersByDeviceAsync(
        Guid deviceId,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord> RecordFailureAsync(
        DevicePairingRecord pairing,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken);

    Task<DevicePairingRecord> UpsertSuccessAsync(
        DevicePairingRecord pairing,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken);

    Task<bool> RemoveByDeviceAndCustomerAsync(
        Guid deviceId,
        Guid customerId,
        CancellationToken cancellationToken);
}
