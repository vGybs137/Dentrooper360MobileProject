using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using Clinic.Sync.Core.Push.Records;
using Clinic.Sync.Core.Push.Validation;

namespace Clinic.Sync.Core.Push;

public static class CorePushDependencyInjection
{
    public static IServiceCollection AddCorePushInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CorePushRequestPayload>, CorePushRequestPayloadValidator>();

        return services;
    }
}
