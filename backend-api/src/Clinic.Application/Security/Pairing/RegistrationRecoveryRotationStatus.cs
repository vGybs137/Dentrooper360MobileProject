namespace Clinic.Application.Security.Pairing;

public enum RegistrationRecoveryRotationStatus
{
    Invalid = 0,
    Rotated = 1,
    ReuseDetected = 2,
    Expired = 3,
    Revoked = 4,
    BindingMismatch = 5,
    DeviceLocked = 6,
    DeviceNotPaired = 7,
    SessionNotExpired = 8,
    SessionIntentionallyRevoked = 9
}
