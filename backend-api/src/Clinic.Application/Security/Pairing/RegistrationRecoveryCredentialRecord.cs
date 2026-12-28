namespace Clinic.Application.Security.Pairing;

public sealed class RegistrationRecoveryCredentialRecord
{
    public required Guid Id { get; init; }

    public required Guid DevicePairingId { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProductId { get; init; }

    public required Guid DeviceId { get; init; }

    public required Guid FamilyId { get; init; }

    public required string CredentialHash { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset LastUsedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; init; }

    public DateTimeOffset? RevokedAt { get; init; }

    public string? RevocationReason { get; init; }

    public Guid? ReplacedByCredentialId { get; init; }
}
