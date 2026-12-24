namespace Clinic.Application.Security.Pairing;

public interface IRegistrationRecoveryCredentialRepository
{
    Task ReplaceActiveForRegistrationAsync(
        RegistrationRecoveryCredentialRecord credential,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    Task<RegistrationRecoveryRotationResult> RotateByHashAsync(
        string credentialHash,
        DateTimeOffset nowUtc,
        TimeSpan inactivityLifetime,
        Guid replacementCredentialId,
        string replacementCredentialHash,
        CancellationToken cancellationToken);

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);
}
