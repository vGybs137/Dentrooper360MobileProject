namespace Clinic.Contracts.Auth;

public static class MobileSyncScopeCodes
{
    public const string FullClinic = "full_clinic";

    public const string ProviderPanel = "provider_panel";

    public static bool IsKnown(string? value) =>
        value is FullClinic or ProviderPanel;
}
