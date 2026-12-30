namespace Clinic.Application.Security.Authentication;

/// <summary>
/// Operator login eligibility. Missing specialty is not an authentication gate.
/// Core <see cref="AuthOperatorRecord.IsLocked"/> is independent of mobile <see cref="AuthOperatorRecord.LockedUntil"/>.
/// </summary>
internal static class OperatorAuthentication
{
    public static bool IsDisabled(AuthOperatorRecord operatorAccount) =>
        !operatorAccount.IsActive || !operatorAccount.IsAccountEnabled;

    public static bool IsCoreLocked(AuthOperatorRecord operatorAccount) =>
        operatorAccount.IsLocked;

    public static bool IsMobileLocked(AuthOperatorRecord operatorAccount, DateTimeOffset now) =>
        operatorAccount.LockedUntil is { } lockedUntil && lockedUntil > now;

    public static bool IsExpired(AuthOperatorRecord operatorAccount, DateTimeOffset now) =>
        operatorAccount.HasExpiry &&
        (operatorAccount.ExpiresAt is null || operatorAccount.ExpiresAt <= now);

    public static bool IsCurrentlyLocked(AuthOperatorRecord operatorAccount, DateTimeOffset now) =>
        IsCoreLocked(operatorAccount) || IsMobileLocked(operatorAccount, now);

    public static bool WillLockAfterFailure(AuthOperatorRecord operatorAccount, DateTimeOffset now)
    {
        int attempts = operatorAccount.FailedLoginAttempts;
        if (operatorAccount.LockedUntil is { } lockedUntil && lockedUntil <= now)
            attempts = 0;

        return attempts + 1 >= AuthLockoutDefaults.MaxFailedAttempts;
    }
}
