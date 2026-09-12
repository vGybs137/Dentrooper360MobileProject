using Clinic.Domain.Enums;

namespace Clinic.Domain.Auth;

/// <summary>Stable primary keys for seeded system roles.</summary>
public static class ProviderRoleIds
{
    public const string Reception = "reception";
    public const string Admit = "admit";
    public const string Admin = "admin";
    public const string Provider = "provider";
}

/// <summary>Normalized role names returned to clients (uppercase snake-free tokens).</summary>
public static class ProviderRoleNormalizedNames
{
    public const string Reception = "RECEPTION";
    public const string Admit = "ADMIT";
    public const string Admin = "ADMIN";
    public const string Provider = "PROVIDER";
}

public static class ProviderRoleDefaults
{
    public static readonly (string Id, string Name, string NormalizedName, MobileSyncScope SyncScope)[] Seed =
    [
        (ProviderRoleIds.Reception, "Reception", ProviderRoleNormalizedNames.Reception, MobileSyncScope.FullClinic),
        (ProviderRoleIds.Admit, "Admit", ProviderRoleNormalizedNames.Admit, MobileSyncScope.FullClinic),
        (ProviderRoleIds.Admin, "Admin", ProviderRoleNormalizedNames.Admin, MobileSyncScope.FullClinic),
        (ProviderRoleIds.Provider, "Provider", ProviderRoleNormalizedNames.Provider, MobileSyncScope.ProviderPanel)
    ];
}
