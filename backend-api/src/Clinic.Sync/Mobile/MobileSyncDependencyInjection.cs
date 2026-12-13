using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Orchestration;
using Clinic.Sync.Mobile.Pull.Tables.Appointments;
using Clinic.Sync.Mobile.Pull.Tables.AppointmentTypes;
using Clinic.Sync.Mobile.Pull.Tables.Locations;
using Clinic.Sync.Mobile.Pull.Tables.Payments;
using Clinic.Sync.Mobile.Pull.Tables.Patients;
using Clinic.Sync.Mobile.Pull.Tables.ProviderWorkingHours;
using Clinic.Sync.Mobile.Pull.Tables.Recalls;
using Clinic.Sync.Mobile.Pull.Tables.Services;
using Clinic.Sync.Mobile.Photos;
using Clinic.Sync.Mobile.Pull.Validation;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Orchestration;
using Clinic.Sync.Mobile.Push.Records;
using Clinic.Sync.Mobile.Push.Tables.AppointmentTypes;
using Clinic.Sync.Mobile.Push.Tables.Appointments;
using Clinic.Sync.Mobile.Push.Tables.Locations;
using Clinic.Sync.Mobile.Push.Tables.Patients;
using Clinic.Sync.Mobile.Push.Tables.Payments;
using Clinic.Sync.Mobile.Push.Tables.ProviderWorkingHours;
using Clinic.Sync.Mobile.Push.Tables.Recalls;
using Clinic.Sync.Mobile.Push.Tables.Services;
using Clinic.Sync.Mobile.Push.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Sync.Mobile;

public static class MobileSyncDependencyInjection
{
    public static IServiceCollection AddMobileSyncInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IValidator<MobilePullRequestPayload>, MobilePullRequestPayloadValidator>();
        services.AddScoped<IValidator<MobilePatientPhotoRequestPayload>, MobilePatientPhotoRequestValidator>();
        services.AddScoped<IValidator<MobilePushRequestPayload>, MobilePushRequestPayloadValidator>();
        services.AddScoped<IMobileSyncService, MobileSyncService>();

        services.AddScoped<IMobilePullSyncOrchestrator, MobilePullSyncOrchestrator>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullAppointmentTypeTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullLocationTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullProviderWorkingHoursTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullPatientTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullAppointmentTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullServiceTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullPaymentTableHandler>();
        services.AddScoped<IMobilePullSyncTableHandler, MobilePullRecallTableHandler>();

        services.AddScoped<IMobilePushSyncOrchestrator, MobilePushSyncOrchestrator>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushAppointmentTypeTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushLocationTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushProviderWorkingHoursTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushPatientTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushAppointmentTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushServiceTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushPaymentTableHandler>();
        services.AddScoped<IMobilePushSyncTableHandler, MobilePushRecallTableHandler>();

        return services;
    }
}
