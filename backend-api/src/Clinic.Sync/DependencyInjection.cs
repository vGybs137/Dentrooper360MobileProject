using System.Reflection;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Ack;
using Clinic.Sync.Core.FirstSync;
using Clinic.Sync.Core.Pull;
using Clinic.Sync.Core.Push;
using Clinic.Sync.Mobile;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync;

public static class DependencyInjection
{
    public static IServiceCollection AddSyncInfrastructure(
        this IServiceCollection services,
        Assembly repositoryAssembly)
    {
        services.AddScoped<ICoreSyncService, CoreSyncService>();

        services.AddCorePushInfrastructure(repositoryAssembly);
        services.AddCoreFirstSyncInfrastructure();
        services.AddCorePullInfrastructure();
        services.AddCoreAckInfrastructure();
        services.AddMobileSyncInfrastructure();

        return services;
    }
}
