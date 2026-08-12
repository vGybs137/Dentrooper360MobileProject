using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Push;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync;

public static class DependencyInjection
{
    public static IServiceCollection AddSyncInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ICoreSyncService, CoreSyncService>();

        services.AddCorePushInfrastructure();

        return services;
    }
}
