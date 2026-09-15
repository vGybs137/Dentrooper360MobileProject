namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile sync authorization mode. Clinical JWT sync is the only supported mode.
/// </summary>
public enum MobileSyncAuthMode
{
    /// <summary>Full Watermelon pull/push after login (Bearer JWT + tenant + scope).</summary>
    FullClinical = 2
}
