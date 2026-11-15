namespace Clinic.Domain.Enums;

/// <summary>
/// Controls which customer-scoped rows mobile pull is allowed to replicate.
/// Server decides from membership; pull repositories enforce filtering.
/// </summary>
public enum MobileSyncScope : byte
{
    /// <summary>Entire customer dataset for mobile tables (reception / admit).</summary>
    FullClinic = 0,

    /// <summary>
    /// Provider-assigned working set: own working hours / appointments / services /
    /// payments / recalls. Patients, appointment types, and locations remain full-clinic.
    /// </summary>
    ProviderPanel = 1
}
