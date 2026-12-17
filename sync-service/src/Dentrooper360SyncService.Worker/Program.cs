using Dentrooper360SyncService.Worker;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Configuration.Tenant;
using Dentrooper360SyncService.Worker.Cryptography;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Management;
using Dentrooper360SyncService.Worker.Licensing;
using Dentrooper360SyncService.Worker.Logging;
using Dentrooper360SyncService.Worker.Sync;
using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Worker.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Sql;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.State;
using Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Status;
using Dentrooper360SyncService.Worker.Tenant;
using Microsoft.Extensions.Hosting.WindowsServices;

var builder = Host.CreateApplicationBuilder(args);
ClinicSettings.ApplyEnvironmentApiKey(builder.Configuration);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Dentrooper360SyncService";
});

var serviceLogDirectory = ServiceLogDirectory.Ensure();
builder.Logging.AddProvider(new RollingFileLoggerProvider(serviceLogDirectory));

builder.Services.AddSingleton<ISyncStatusStore, InMemorySyncStatusStore>();
builder.Services.AddSingleton<ManualSyncQueue>();
builder.Services.AddSingleton<SchedulerRuntimeSettings>(services =>
{
    var settings = new SchedulerRuntimeSettings();
    var installed = InstalledServiceSettings.Read(InstalledServiceSettings.DefaultDirectory);
    var interval = installed?.SyncIntervalSeconds is int seconds and > 0
        ? TimeSpan.FromSeconds(seconds)
        : MultiTenantSyncScheduler.DefaultInterval;
    var maxConcurrent = installed?.MaxConcurrentTenants is int configured and > 0
        ? configured
        : MultiTenantSyncScheduler.DefaultMaxConcurrentTenants;
    settings.Apply(interval, maxConcurrent);
    return settings;
});
builder.Services.AddSingleton<HostSchedulerSettingsApplier>();
builder.Services.AddSingleton<TenantResourceCacheInvalidator>();
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<ManagementIpcHostedService>();

builder.Services.AddSingleton<ITripleDesCipher, TripleDesCipher>();
builder.Services.AddSingleton<ServiceDeployment>();
builder.Services.AddSingleton<ClinicSettings>();
builder.Services.AddSingleton<ITenantRuntimeAccessor, TenantRuntimeAccessor>();
builder.Services.AddSingleton<ICoreDatabase, TenantScopedCoreDatabase>();
builder.Services.AddSingleton<ITenantCoreDatabaseFactory, TenantCoreDatabaseFactory>();
builder.Services.AddSingleton<ITenantRefreshTokenStoreFactory, TenantRefreshTokenStoreFactory>();
builder.Services.AddSingleton<ITenantClinicSettingsResolver, TenantClinicSettingsResolver>();
builder.Services.AddSingleton<ITenantRegistry>(services =>
    new DeploymentTenantRegistry(
        services.GetRequiredService<ServiceDeployment>(),
        services.GetRequiredService<ILoggerFactory>()));
builder.Services.AddSingleton<ITenantAuthSessionProvider, TenantAuthSessionProvider>();
builder.Services.AddSingleton<ITenantSyncEligibility, TenantLicenseSyncEligibility>();
builder.Services.AddHttpClient(ClinicApiClient.HttpClientName)
    .ConfigureHttpClient(client => client.Timeout = ClinicApiClient.Timeout);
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
builder.Services.AddSingleton<ICorePushOutboxAcknowledger, SqlCorePushOutboxAcknowledger>();
foreach (var (tableName, procedureName) in CorePushTableHandlers.Registrations)
{
    var registeredTable = tableName;
    var registeredProcedure = procedureName;
    builder.Services.AddSingleton<ICorePushTableHandler>(services =>
        new SqlCorePushTableHandler(
            services.GetRequiredService<ICoreDatabase>(),
            registeredTable,
            registeredProcedure));
}
builder.Services.AddSingleton<ICorePushSyncOrchestrator, CorePushSyncOrchestrator>();
builder.Services.AddSingleton<ICoreFirstSyncStateStore, FileCoreFirstSyncStateStore>();
foreach (var (tableName, procedureName) in CoreFirstSyncTableHandlers.Registrations)
{
    var capturedTableName = tableName;
    var capturedProcedureName = procedureName;
    builder.Services.AddSingleton<ICoreFirstSyncTableHandler>(services =>
        new SqlCoreFirstSyncTableHandler(
            services.GetRequiredService<ICoreDatabase>(),
            capturedTableName,
            capturedProcedureName));
}
builder.Services.AddSingleton<ICoreFirstSyncOrchestrator, CoreFirstSyncOrchestrator>();
builder.Services.AddSingleton<IPersonPhotoReader, SqlPersonPhotoReader>();
builder.Services.AddSingleton<IPhotoSyncStateStore, FilePhotoSyncStateStore>();
builder.Services.AddSingleton<IPersonPhotoSyncOrchestrator, PersonPhotoSyncOrchestrator>();
builder.Services.AddSingleton<ISyncEngine, ClinicSyncEngine>();
builder.Services.AddSingleton<TenantExecutionLock>();
builder.Services.AddSingleton<TenantSyncCoordinator>();
builder.Services.AddSingleton(services =>
    new MultiTenantSyncScheduler(
        services.GetRequiredService<ITenantRegistry>(),
        services.GetRequiredService<TenantSyncCoordinator>(),
        services.GetRequiredService<ITenantSyncEligibility>(),
        services.GetRequiredService<ILogger<MultiTenantSyncScheduler>>(),
        services.GetRequiredService<ISyncStatusStore>(),
        services.GetRequiredService<ManualSyncQueue>(),
        services.GetRequiredService<SchedulerRuntimeSettings>()));

var host = builder.Build();
host.Run();
