using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class ProviderSession : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string ProviderId { get; set; } = null!;

    /// <summary>
    /// Authenticated operator. Required for newly issued sessions so operator identity is not lost.
    /// Clinical authorization remains provider-scoped until P1-03.
    /// </summary>
    public Guid? OperatorId { get; set; }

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

    public Operator? Operator { get; set; }

    public DevicePairing DevicePairing { get; set; } = null!;
}
