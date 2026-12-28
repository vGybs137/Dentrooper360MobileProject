namespace Clinic.Application.Security.Tokens;

/// <summary>
/// Persisted session metadata associated with a consumed or rotated opaque refresh credential.
/// Raw credentials are never stored.
/// </summary>
public sealed class SessionRefreshIdentity
{
    public required Guid TokenId { get; init; }

    public required Guid SessionId { get; init; }

    public required string TokenKind { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProductId { get; init; }

    public string? InstallationId { get; init; }

    public Guid? RegistrationId { get; init; }

    public Guid? DeviceId { get; init; }

    public required DateTimeOffset SessionExpiresAt { get; init; }
}
