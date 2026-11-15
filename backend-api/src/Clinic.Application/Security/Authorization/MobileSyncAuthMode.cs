namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile sync authorization mode. Clinical JWT sync is the only supported mode.
/// Fine-grained table scope comes from JWT <c>sync_scope</c> / DB membership, not from this enum.
/// </summary>
public enum MobileSyncAuthMode
{
    /// <summary>Authenticated Watermelon pull/push (Bearer JWT + tenant + scope claims).</summary>
    FullClinical = 2,

    /// <summary>Desktop/core Watermelon sync (Bearer JWT bound to customer + product).</summary>
    Core = 3
}
