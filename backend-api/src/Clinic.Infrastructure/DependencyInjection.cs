using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security.Audit;
using Clinic.Infrastructure.Crm;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Repositories.Auth;
using Clinic.Infrastructure.Repositories.Sync.Core.Ack;
using Clinic.Infrastructure.Repositories.Sync.Core.Pull;
using Clinic.Infrastructure.Repositories.Sync.Core.PersonPhotos;
using Clinic.Infrastructure.Repositories.Sync.Core.Push;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Photos;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Push;
using Clinic.Infrastructure.Security.Audit;
using Clinic.Sync.Core.Ack.Abstraction;
using Clinic.Sync.Core.Pull;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Tables.Appointments;
using Clinic.Sync.Core.Push.Tables.Patients;
using Clinic.Sync.Core.Push.Tables.Persons;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Clinic.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:DefaultConnection' is not configured.");

        services.AddDbContext<ClinicDbContext>((_, options) =>
        {
            options.UseSqlServer(
                connectionString,
                sqlOptions => sqlOptions.EnableRetryOnFailure()
            );
        });

        services.AddSingleton<ICrmCustomerValidationClient>(sp =>
        {
            IOptions<CrmOptions> crmOptions = sp.GetRequiredService<IOptions<CrmOptions>>();
            HttpClient httpClient = new()
            {
                BaseAddress = new Uri(crmOptions.Value.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute),
                Timeout = TimeSpan.FromSeconds(15)
            };

            return new CrmCustomerValidationClient(httpClient, crmOptions);
        });

        services.AddScoped<ICoreSessionRepository, CoreSessionRepository>();
        services.AddScoped<IDeviceSessionRepository, DeviceSessionRepository>();
        services.AddScoped<IOperatorSessionRepository, OperatorSessionRepository>();
        services.AddScoped<IRegistrationRecoveryCredentialRepository, RegistrationRecoveryCredentialRepository>();
        services.AddScoped<ISessionRefreshTokenRepository, SessionRefreshTokenRepository>();
        services.AddScoped<IAuthProviderRepository, AuthProviderRepository>();
        services.AddScoped<IAuthOperatorRepository, AuthOperatorRepository>();
        services.AddScoped<IProviderClinicMembershipRepository, ProviderClinicMembershipRepository>();
        services.AddScoped<ICustomerDefaultCurrencyRepository, CustomerDefaultCurrencyRepository>();
        services.AddScoped<IDevicePairingRepository, DevicePairingRepository>();
        services.AddScoped<EfAuthAuditService>();
        services.AddScoped<IAuthAuditService>(sp => sp.GetRequiredService<EfAuthAuditService>());
        services.AddSingleton(sp => new CoreClinicalApplyOptions
        {
            Enabled = sp.GetRequiredService<IConfiguration>()
                .GetValue(CoreClinicalApplyOptions.ConfigurationKey, false)
        });
        services.AddScoped<ICorePushSyncUnitOfWork, CorePushSyncUnitOfWork>();
        services.AddScoped<PersonPhotoBatchRepository>();
        services.AddScoped<MobilePatientPhotoRepository>();
        services.AddScoped<ICorePullOutboxRepository, CorePullOutboxRepository>();
        services.AddScoped<ICorePullSyncTableRepository<CorePushPersonPayload>, CorePullSyncPersonRepository>();
        services.AddScoped<ICorePullSyncTableRepository<CorePushPatientPayload>, CorePullSyncPatientRepository>();
        services.AddScoped<ICorePullSyncTableRepository<CorePushAppointmentPayload>, CorePullSyncAppointmentRepository>();
        services.AddScoped<ICoreAckOutboxRepository, CoreAckOutboxRepository>();
        services.AddScoped<ICoreAckLiveEntityRepository, CoreAckLiveEntityRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullLocationRecord>, MobilePullSyncLocationRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullProviderWorkingHoursRecord>, MobilePullSyncProviderWorkingHoursRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullAppointmentTypeRecord>, MobilePullSyncAppointmentTypeRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullPatientRecord>, MobilePullSyncPatientRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullAppointmentRecord>, MobilePullSyncAppointmentRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullServiceRecord>, MobilePullSyncServiceRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullPaymentRecord>, MobilePullSyncPaymentRepository>();
        services.AddScoped<IMobilePullSyncTableRepository<MobilePullRecallRecord>, MobilePullSyncRecallRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushLocationRecord>, MobilePushSyncLocationRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushProviderWorkingHoursRecord>, MobilePushSyncProviderWorkingHoursRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushAppointmentTypeRecord>, MobilePushSyncAppointmentTypeRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushPatientRecord>, MobilePushSyncPatientRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushAppointmentRecord>, MobilePushSyncAppointmentRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushServiceRecord>, MobilePushSyncServiceRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushPaymentRecord>, MobilePushSyncPaymentRepository>();
        services.AddScoped<IMobilePushSyncTableRepository<MobilePushRecallRecord>, MobilePushSyncRecallRepository>();
        services.AddScoped<IMobilePushSyncOutboxRepository, MobilePushSyncOutboxRepository>();

        return services;
    }
}
