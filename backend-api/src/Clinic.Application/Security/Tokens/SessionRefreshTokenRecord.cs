namespace Clinic.Application.Security.Tokens;

public sealed class SessionRefreshTokenRecord
{
    public required Guid Id { get; init; }

    public required string TokenKind { get; init; }

    public required Guid SessionId { get; init; }

    public Guid? CoreSessionId { get; init; }

    public Guid? DeviceSessionId { get; init; }

    public Guid? DevicePairingId { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProductId { get; init; }

    public string? InstallationId { get; init; }

    public Guid? DeviceId { get; init; }

    public required string TokenHash { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; init; }

    public DateTimeOffset? RevokedAt { get; init; }

    public Guid? ReplacedByTokenId { get; init; }
}
