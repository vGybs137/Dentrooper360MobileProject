namespace Clinic.Application.Security.Pairing;

public sealed class RegistrationRecoveryRotationResult
{
    public required RegistrationRecoveryRotationStatus Status { get; init; }

    public IssuedRegistrationRecoveryCredential? Credential { get; init; }

    public Guid? DevicePairingId { get; init; }

    public Guid? CustomerId { get; init; }

    public string? ProductId { get; init; }

    public Guid? DeviceId { get; init; }
}
