using Clinic.Sync.Core.FirstSync.Orchestration;
using Clinic.Sync.Core.FirstSync.Records;
using Clinic.Sync.Core.FirstSync.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Core.FirstSync;

public static class CoreFirstSyncDependencyInjection
{
    public static IServiceCollection AddCoreFirstSyncInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CoreFirstSyncRequestPayload>, CoreFirstSyncRequestPayloadValidator>();
        services.AddScoped<ICoreFirstSyncSyncOrchestrator, CoreFirstSyncSyncOrchestrator>();
        return services;
    }
}
