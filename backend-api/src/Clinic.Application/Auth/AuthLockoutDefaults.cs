namespace Clinic.Application.Auth;

public static class AuthLockoutDefaults
{
    public const int MaxFailedAttempts = 5;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
}
