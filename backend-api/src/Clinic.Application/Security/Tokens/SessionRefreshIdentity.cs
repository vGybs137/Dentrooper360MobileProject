namespace Clinic.Application.Security.Tokens;

/// <summary>
/// Identity of a core or device refresh JWT. The raw token is never stored.
/// </summary>
public sealed class SessionRefreshIdentity
{
    public required Guid TokenId { get; init; }

    public required Guid SessionId { get; init; }

    public required string TokenKind { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProductId { get; init; }

    public Guid? DeviceId { get; init; }

    public required string TokenHash { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
