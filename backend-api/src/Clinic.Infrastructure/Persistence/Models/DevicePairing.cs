namespace Clinic.Infrastructure.Persistence.Models;

public sealed class DevicePairing
{
    public Guid Id { get; set; }

    public Guid? CustomerId { get; set; }

    public string ProductId { get; set; } = null!;

    public Guid DeviceId { get; set; }

    public string DeviceName { get; set; } = null!;

    public string Platform { get; set; } = null!;

    public string Version { get; set; } = null!;

    public string ApiKeyHash { get; set; } = null!;

    /// <summary>
    /// Hash of the QR registration key used at pair time. Distinct from
    /// <see cref="ApiKeyHash"/>, which stores the rotated long-term device key.
    /// </summary>
    public string? RegistrationKeyHash { get; set; }

    public DateTimeOffset? PairedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int FailedAttempts { get; set; }

    public bool IsLocked { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public long ConcurrencyVersion { get; set; } = 1;

    public ICollection<DeviceSession> DeviceSessions { get; set; } = [];

    public ICollection<ProviderSession> ProviderSessions { get; set; } = [];

    public ICollection<RegistrationRecoveryCredential> RecoveryCredentials { get; set; } = [];
}
