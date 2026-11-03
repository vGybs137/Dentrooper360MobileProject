using Dentrooper360SyncService;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing.Reader;
using Dentrooper360SyncService.Licensing.Validator;
using Dentrooper360SyncService.Sync;
using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Sync.Core.Pull.Abstraction;
using Dentrooper360SyncService.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Sync.Core.Pull.Tables.Appointments;
using Dentrooper360SyncService.Sync.Core.Pull.Tables.Patients;
using Dentrooper360SyncService.Sync.Core.Pull.Tables.Persons;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Scheduling;
using Microsoft.Extensions.Hosting.WindowsServices;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Dentrooper360SyncService";
});

builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<ITripleDesCipher, TripleDesCipher>();
builder.Services.AddSingleton<CoreDatabase>();
builder.Services.AddSingleton<ServiceDeployment>();
builder.Services.AddSingleton<ClinicSettings>();
builder.Services.AddSingleton<IServerDate, ServerDate>();
builder.Services.AddSingleton<ILicenseDataReader, LicenseDataReader>();
builder.Services.AddSingleton<IClientLicenseValidator, ClientLicenseValidator>();
builder.Services.AddHttpClient(ClinicApiClient.HttpClientName, (services, client) =>
{
    var clinic = services.GetRequiredService<ClinicSettings>();
    if (!string.IsNullOrWhiteSpace(clinic.BaseUrl) && Uri.TryCreate(clinic.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var uri))
    {
        client.BaseAddress = uri;
    }
});
builder.Services.AddSingleton<IClinicApiClient, ClinicApiClient>();
builder.Services.AddSingleton<ICoreAuthRefreshTokenStore, DpapiCoreAuthRefreshTokenStore>();
builder.Services.AddSingleton<ICoreAuthSessionService, CoreAuthSessionService>();
builder.Services.AddSingleton(services =>
    new Lazy<ICoreAuthSessionService>(services.GetRequiredService<ICoreAuthSessionService>));
builder.Services.AddSingleton<ICorePullPersonApplicator, SqlCorePullPersonApplicator>();
builder.Services.AddSingleton<ICorePullPatientApplicator, SqlCorePullPatientApplicator>();
builder.Services.AddSingleton<ICorePullAppointmentApplicator, SqlCorePullAppointmentApplicator>();
builder.Services.AddSingleton<ICorePullTableHandler, CorePullPersonTableHandler>();
builder.Services.AddSingleton<ICorePullTableHandler, CorePullPatientTableHandler>();
builder.Services.AddSingleton<ICorePullTableHandler, CorePullAppointmentTableHandler>();
builder.Services.AddSingleton<ICorePullSyncOrchestrator, CorePullSyncOrchestrator>();
builder.Services.AddSingleton<ICoreAckSyncOrchestrator, CoreAckSyncOrchestrator>();
builder.Services.AddSingleton<ISyncEngine, ClinicPullSyncEngine>();
builder.Services.AddSingleton<TenantExecutionLock>();
builder.Services.AddSingleton<TenantSyncCoordinator>();
builder.Services.AddSingleton<SyncScheduler>();

var host = builder.Build();
host.Run();
