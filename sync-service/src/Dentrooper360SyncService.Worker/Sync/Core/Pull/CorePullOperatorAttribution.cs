namespace Dentrooper360SyncService.Worker.Sync.Core.Pull;

/// <summary>
/// Fail-closed Core apply gate for mobile-originated operations.
/// P1-04 carries trusted operator attribution. Stamping <c>CodeOperateur</c> remains P4/P5.
/// </summary>
internal static class CorePullOperatorAttribution
{
    public const string AuthorRequiredCode = "AUTHOR_REQUIRED";
    public const string StampingPendingCode = "CORE_APPLY_ATTRIBUTION_PENDING";

    public static (string Code, string Message)? RejectReason(string? operatorCoreId)
    {
        string? author = string.IsNullOrWhiteSpace(operatorCoreId) ? null : operatorCoreId.Trim();
        if (author is null || string.Equals(author, "-1", StringComparison.Ordinal))
        {
            return (
                AuthorRequiredCode,
                "Core apply refused an operation with missing or legacy operator attribution.");
        }

        return (
            StampingPendingCode,
            "Core apply cannot stamp the trusted CodeOperateur until P4/P5. The operation was not applied as audit author -1.");
    }
}
