namespace Clinic.Domain.Enums;

/// <summary>
/// Controls which customer-scoped rows mobile pull is allowed to replicate.
/// Filtering by scope is applied in later sync phases; auth/contracts echo it from Phase 0.
/// </summary>
public enum MobileSyncScope : byte
{
    /// <summary>Entire customer dataset for mobile tables (reception / admit).</summary>
    FullClinic = 0,

    /// <summary>Provider-assigned working set only (doctors / clinical providers).</summary>
    ProviderPanel = 1
}
