using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class ProviderSession : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string ProviderId { get; set; } = null!;

    public Guid DevicePairingId { get; set; }

    public Guid DeviceId { get; set; }

    public string CredentialHash { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastActivityAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset AbsoluteExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }

    public long ConcurrencyVersion { get; set; } = 1;

    public Provider Provider { get; set; } = null!;

    public DevicePairing DevicePairing { get; set; } = null!;
}
