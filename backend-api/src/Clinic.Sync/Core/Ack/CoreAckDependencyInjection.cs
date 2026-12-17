using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Sync.Core.Ack.Orchestration;
using Clinic.Sync.Core.Ack.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Core.Ack;

public static class CoreAckDependencyInjection
{
    public static IServiceCollection AddCoreAckInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CoreAckRequestPayload>, CoreAckRequestPayloadValidator>();
        services.AddScoped<ICoreAckSyncOrchestrator, CoreAckSyncOrchestrator>();

        return services;
    }
}
