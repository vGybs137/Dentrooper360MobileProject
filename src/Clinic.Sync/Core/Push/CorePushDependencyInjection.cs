using Clinic.Sync.Core.Push.Orchestration;
using Clinic.Sync.Core.Push.Records;
using Clinic.Sync.Core.Push.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Core.Push;

public static class CorePushDependencyInjection
{
    public static IServiceCollection AddCorePushInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CorePushRequestPayload>, CorePushRequestPayloadValidator>();

        services.AddScoped<ICorePushSyncOrchestrator, CorePushSyncOrchestrator>();

        return services;
    }
}
