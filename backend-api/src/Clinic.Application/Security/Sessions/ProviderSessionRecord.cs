namespace Clinic.Application.Security.Sessions;

public sealed class ProviderSessionRecord
{
    public required Guid Id { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProviderId { get; init; }

    public Guid? OperatorId { get; init; }

    public required Guid DevicePairingId { get; init; }

    public required Guid DeviceId { get; init; }

    public required string CredentialHash { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset LastActivityAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required DateTimeOffset AbsoluteExpiresAt { get; init; }

    public DateTimeOffset? RevokedAt { get; init; }

    public string? RevocationReason { get; init; }
}
