namespace Clinic.Application.Auth.Abstractions;

public sealed class RefreshTokenRecord
{
    public required Guid Id { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProviderId { get; init; }

    public required string TokenHash { get; init; }

    /// <summary>Refresh-token family for rotation reuse detection.</summary>
    public required Guid FamilyId { get; init; }

    /// <summary>Paired device that owns this refresh session, when known.</summary>
    public string? DeviceId { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? RevokedAt { get; init; }

    public Guid? ReplacedByTokenId { get; init; }
}
