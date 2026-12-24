namespace Clinic.Application.Security.Pairing;

public interface IRegistrationRecoveryCredentialService
{
    Task<IssuedRegistrationRecoveryCredential> IssueForRegistrationAsync(
        Guid devicePairingId,
        Guid customerId,
        string productId,
        Guid deviceId,
        CancellationToken cancellationToken);

    Task<RegistrationRecoveryRotationResult> RotateAsync(
        string rawCredential,
        CancellationToken cancellationToken);

    Task<RegistrationRecoverySessionResult> RecoverExpiredSessionAsync(
        Guid customerId,
        Guid deviceId,
        string rawCredential,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        string reason,
        CancellationToken cancellationToken);
}
