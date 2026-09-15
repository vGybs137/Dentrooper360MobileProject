namespace Clinic.Application.Auth.Abstractions;

public sealed class DevicePairingRecord
{
    public Guid Id { get; init; }

    public Guid? CustomerId { get; init; }

    public required string ProductId { get; init; }

    public required Guid DeviceId { get; init; }

    public required string DeviceName { get; init; }

    public required string Platform { get; init; }

    public required string Version { get; init; }

    public required string ApiKeyHash { get; init; }

    public string? RegistrationKeyHash { get; init; }

    public DateTimeOffset? PairedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }

    public int FailedAttempts { get; init; }

    public bool IsLocked { get; init; }

    public DateTimeOffset? LockedUntil { get; init; }
}
