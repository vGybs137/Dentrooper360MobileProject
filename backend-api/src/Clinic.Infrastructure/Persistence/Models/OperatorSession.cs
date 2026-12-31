using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class OperatorSession : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Authenticated operator. Required for every clinical session.</summary>
    public Guid OperatorId { get; set; }

    /// <summary>Linked clinical provider. Distinct from the authenticated operator.</summary>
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

    public Operator Operator { get; set; } = null!;

    public DevicePairing DevicePairing { get; set; } = null!;
}
