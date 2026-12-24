using Clinic.Application.Security.Tokens;

namespace Clinic.Application.Security.Pairing;

public sealed class RegistrationRecoverySessionResult
{
    public required RegistrationRecoveryRotationStatus Status { get; init; }

    public IssuedRegistrationRecoveryCredential? RecoveryCredential { get; init; }

    public DeviceSessionTokens? DeviceSession { get; init; }

    public Guid? DevicePairingId { get; init; }

    public Guid? CustomerId { get; init; }

    public string? ProductId { get; init; }

    public Guid? DeviceId { get; init; }
}
