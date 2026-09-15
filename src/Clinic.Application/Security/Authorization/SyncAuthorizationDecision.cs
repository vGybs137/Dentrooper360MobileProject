namespace Clinic.Application.Security.Authorization;

public enum SyncAuthorizationStatus
{
    Allowed = 1,
    Unauthorized = 2,
    Forbidden = 3
}

/// <summary>
/// Result of mobile/core sync authorization.
/// Claimed role/scope are carried for future permission policies; DB membership
/// remains the source of truth for which rows are synced.
/// </summary>
public sealed class SyncAuthorizationDecision
{
    public required SyncAuthorizationStatus Status { get; init; }

    public MobileSyncAuthMode? Mode { get; init; }

    public string? ProviderId { get; init; }

    public string? ClaimedRole { get; init; }

    public string? ClaimedSyncScope { get; init; }

    public int? ClaimedScopeVersion { get; init; }

    public static SyncAuthorizationDecision Allow(
        MobileSyncAuthMode mode,
        string? providerId = null,
        string? claimedRole = null,
        string? claimedSyncScope = null,
        int? claimedScopeVersion = null) =>
        new()
        {
            Status = SyncAuthorizationStatus.Allowed,
            Mode = mode,
            ProviderId = providerId,
            ClaimedRole = claimedRole,
            ClaimedSyncScope = claimedSyncScope,
            ClaimedScopeVersion = claimedScopeVersion
        };

    public static SyncAuthorizationDecision Unauthorized() =>
        new() { Status = SyncAuthorizationStatus.Unauthorized };

    public static SyncAuthorizationDecision Forbidden() =>
        new() { Status = SyncAuthorizationStatus.Forbidden };
}
