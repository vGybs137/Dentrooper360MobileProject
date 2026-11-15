using Clinic.Contracts.Auth;
using Clinic.Domain.Enums;

namespace Clinic.Application.Auth.Helpers;

public static class MobileSyncScopeMapper
{
    public static string ToContract(MobileSyncScope scope) =>
        scope switch
        {
            MobileSyncScope.ProviderPanel => MobileSyncScopeCodes.ProviderPanel,
            _ => MobileSyncScopeCodes.FullClinic
        };

    public static MobileSyncScope FromContract(string? value) =>
        value switch
        {
            MobileSyncScopeCodes.ProviderPanel => MobileSyncScope.ProviderPanel,
            _ => MobileSyncScope.FullClinic
        };
}
