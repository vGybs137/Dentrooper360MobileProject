namespace Clinic.Sync.Core.Pull;

/// <summary>
/// Server-side dispatch gate for mobile-originated clinical Core pull.
/// Default is fail-closed until P4/P5 can stamp trusted <c>CodeOperateur</c>.
/// Core-to-mobile push is unaffected.
/// </summary>
public sealed class CoreClinicalApplyOptions
{
    public const string ConfigurationKey = "CoreSync:ClinicalApplyEnabled";

    public bool Enabled { get; init; }
}
