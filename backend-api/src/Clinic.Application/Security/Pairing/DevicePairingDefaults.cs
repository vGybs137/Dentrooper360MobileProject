namespace Clinic.Application.Security.Pairing;

public static class DevicePairingDefaults
{
    public const int MaxDevicesPerCustomer = 3;

    public const int MaxCustomersPerDevice = 2;

    public const int MaxFailedAttempts = 3;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(10);
}
