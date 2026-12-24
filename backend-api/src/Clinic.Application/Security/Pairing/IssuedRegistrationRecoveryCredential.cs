namespace Clinic.Application.Security.Pairing;

public sealed class IssuedRegistrationRecoveryCredential
{
    public required Guid CredentialId { get; init; }

    public required Guid FamilyId { get; init; }

    public required string RawToken { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
