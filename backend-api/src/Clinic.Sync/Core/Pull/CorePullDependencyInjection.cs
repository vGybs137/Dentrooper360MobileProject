using Clinic.Contracts.Sync.Core.Pull;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Orchestration;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Pull.Tables.Appointments;
using Clinic.Sync.Core.Pull.Tables.Patients;
using Clinic.Sync.Core.Pull.Tables.Persons;
using Clinic.Sync.Core.Pull.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Core.Pull;

public static class CorePullDependencyInjection
{
    public static IServiceCollection AddCorePullInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CorePullRequestPayload>, CorePullRequestPayloadValidator>();
        services.AddScoped<ICorePullSyncOrchestrator, CorePullSyncOrchestrator>();
        services.AddScoped<ICorePullSyncTableHandler, CorePullPersonTableHandler>();
        services.AddScoped<ICorePullSyncTableHandler, CorePullPatientTableHandler>();
        services.AddScoped<ICorePullSyncTableHandler, CorePullAppointmentTableHandler>();

        return services;
    }
}
