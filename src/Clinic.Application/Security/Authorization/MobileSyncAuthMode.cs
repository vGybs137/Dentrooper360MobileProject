namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Distinguishes pairing bootstrap catalog sync from JWT-gated clinical sync.
/// </summary>
public enum MobileSyncAuthMode
{
    /// <summary>Allowlisted catalog pull after device pair (API key). No PHI.</summary>
    BootstrapCatalog = 1,

    /// <summary>Full Watermelon pull/push after login (Bearer JWT + tenant + scope).</summary>
    FullClinical = 2
}
