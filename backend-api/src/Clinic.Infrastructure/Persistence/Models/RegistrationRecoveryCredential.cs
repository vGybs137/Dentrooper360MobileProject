using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class RegistrationRecoveryCredential : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public Guid DevicePairingId { get; set; }

    public Guid CustomerId { get; set; }

    public string ProductId { get; set; } = null!;

    public Guid DeviceId { get; set; }

    public Guid FamilyId { get; set; }

    public string CredentialHash { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastUsedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }

    public Guid? ReplacedByCredentialId { get; set; }

    public long ConcurrencyVersion { get; set; } = 1;

    public DevicePairing DevicePairing { get; set; } = null!;
}
