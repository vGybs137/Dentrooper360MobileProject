using Clinic.Sync.Common.Services;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Pull.Validation;
using Clinic.Sync.Mobile.Push.Records;
using Clinic.Sync.Mobile.Push.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Mobile;

public static class MobileSyncDependencyInjection
{
    public static IServiceCollection AddMobileSyncInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<MobilePullRequestPayload>, MobilePullRequestPayloadValidator>();
        services.AddScoped<IValidator<MobilePushRequestPayload>, MobilePushRequestPayloadValidator>();
        services.AddScoped<IMobileSyncService, MobileSyncService>();

        return services;
    }
}
