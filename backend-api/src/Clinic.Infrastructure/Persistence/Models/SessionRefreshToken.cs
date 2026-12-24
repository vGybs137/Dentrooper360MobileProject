using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class SessionRefreshToken : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public string TokenKind { get; set; } = null!;

    public Guid SessionId { get; set; }

    public Guid? CoreSessionId { get; set; }

    public Guid? DeviceSessionId { get; set; }

    public Guid? DevicePairingId { get; set; }

    public Guid CustomerId { get; set; }

    public string ProductId { get; set; } = null!;

    public string? InstallationId { get; set; }

    public Guid? DeviceId { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public Guid? ReplacedByTokenId { get; set; }

    public long ConcurrencyVersion { get; set; } = 1;

    public CoreSession? CoreSession { get; set; }

    public DeviceSession? DeviceSession { get; set; }
}
