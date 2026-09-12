namespace Clinic.Application.Auth;

public static class DevicePairingDefaults
{
    public const int MaxDevicesPerCustomer = 3;

    public const int MaxCustomersPerDevice = 2;

    public const int MaxFailedAttempts = 5;

    public static readonly TimeSpan LockoutDuration = AuthLockoutDefaults.LockoutDuration;
}
