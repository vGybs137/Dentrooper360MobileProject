namespace Clinic.Application.Auth.Abstractions;

public sealed class SessionRefreshTokenRecord
{
    public required Guid Id { get; init; }

    public required string TokenKind { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProductId { get; init; }

    public Guid? DeviceId { get; init; }

    /// <summary>Session family. Logout and reuse revocation cover every token in the family.</summary>
    public required Guid SessionId { get; init; }

    public required string TokenHash { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? RevokedAt { get; init; }

    public Guid? ReplacedByTokenId { get; init; }
}
