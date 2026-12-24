namespace Clinic.Application.Security.Tokens;

public enum SessionRefreshStatus
{
    Invalid = 0,
    Rotated = 1,
    ReuseDetected = 2,
    Expired = 3,
    Revoked = 4,
    DeviceLocked = 5,
    DeviceMismatch = 6
}
