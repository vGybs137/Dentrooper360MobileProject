using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public sealed class ProviderRefreshToken : IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string ProviderId { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    public Guid FamilyId { get; set; }

    public string? DeviceId { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public Guid? ReplacedByTokenId { get; set; }

    public Provider Provider { get; set; } = null!;

    public ProviderRefreshToken? ReplacedByToken { get; set; }
}
