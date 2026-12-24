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

    Task<RegistrationRecoveryRotationResult> RecoverDeviceSessionByHashAsync(
        string credentialHash,
        Guid expectedCustomerId,
        Guid expectedDeviceId,
        DateTimeOffset nowUtc,
        TimeSpan recoveryInactivityLifetime,
        TimeSpan deviceRefreshInactivityLifetime,
        Guid replacementCredentialId,
        string replacementCredentialHash,
        Guid newDeviceSessionId,
        Guid newRefreshTokenId,
        string newRefreshTokenHash,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        DateTimeOffset revokedAt,
        string reason,
        CancellationToken cancellationToken);
}
