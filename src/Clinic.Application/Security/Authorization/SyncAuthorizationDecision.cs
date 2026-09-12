namespace Clinic.Application.Security.Authorization;

public enum SyncAuthorizationStatus
{
    Allowed = 1,
    Unauthorized = 2,
    Forbidden = 3
}

public sealed class SyncAuthorizationDecision
{
    public required SyncAuthorizationStatus Status { get; init; }

    public MobileSyncAuthMode? Mode { get; init; }

    public static SyncAuthorizationDecision Allow(MobileSyncAuthMode mode) =>
        new() { Status = SyncAuthorizationStatus.Allowed, Mode = mode };

    public static SyncAuthorizationDecision Unauthorized() =>
        new() { Status = SyncAuthorizationStatus.Unauthorized };

    public static SyncAuthorizationDecision Forbidden() =>
        new() { Status = SyncAuthorizationStatus.Forbidden };
}
