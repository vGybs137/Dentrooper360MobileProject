using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class SessionRefreshToken : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public string TokenKind { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public string ProductId { get; set; } = null!;

    public Guid? DeviceId { get; set; }

    public Guid SessionId { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public Guid? ReplacedByTokenId { get; set; }
}
