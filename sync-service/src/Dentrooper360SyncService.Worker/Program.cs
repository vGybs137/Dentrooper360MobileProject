using Dentrooper360SyncService;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Configuration.Tenant;
using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Ipc;
using Dentrooper360SyncService.Licensing;
using Dentrooper360SyncService.Logging;
using Dentrooper360SyncService.Sync;
using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Sync.Core.Pull.Abstraction;
using Dentrooper360SyncService.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Sync.Core.Pull.Tables.Appointments;
using Dentrooper360SyncService.Sync.Core.Pull.Tables.Patients;
using Dentrooper360SyncService.Sync.Core.Pull.Tables.Persons;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Sync.Core.FirstSync.Orchestration;
using Dentrooper360SyncService.Sync.Core.FirstSync.Sql;
using Dentrooper360SyncService.Sync.Core.FirstSync.State;
using Dentrooper360SyncService.Sync.Core.Push.Abstraction;
using Dentrooper360SyncService.Sync.Core.Push.Orchestration;
using Dentrooper360SyncService.Sync.Core.Push.Sql;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Status;
using Dentrooper360SyncService.Tenant;
using Microsoft.Extensions.Hosting.WindowsServices;

var builder = Host.CreateApplicationBuilder(args);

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
builder.Services.AddSingleton<ITenantClinicSettingsResolver>(services =>
{
    var deployment = services.GetRequiredService<ServiceDeployment>();
    return new TenantClinicSettingsResolver(
        services.GetRequiredService<IConfiguration>(),
        allowConfigurationFallback: deployment.Mode == ServiceDeploymentMode.OnPremise);
});
builder.Services.AddSingleton<ITenantRegistry>(services =>
    new DeploymentTenantRegistry(
        services.GetRequiredService<ServiceDeployment>(),
        services.GetRequiredService<ILoggerFactory>()));
builder.Services.AddSingleton<ITenantAuthSessionProvider, TenantAuthSessionProvider>();
builder.Services.AddSingleton<ITenantSyncEligibility, TenantLicenseSyncEligibility>();
builder.Services.AddHttpClient(ClinicApiClient.HttpClientName);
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
builder.Services.AddSingleton<ICorePushTableHandler>(services =>
    new SqlCorePushTableHandler(services.GetRequiredService<ICoreDatabase>(), SyncTableNames.Locations, "SP_ClaimPushLocations"));
builder.Services.AddSingleton<ICorePushTableHandler>(services =>
    new SqlCorePushTableHandler(services.GetRequiredService<ICoreDatabase>(), SyncTableNames.Persons, "SP_ClaimPushPersons"));
builder.Services.AddSingleton<ICorePushTableHandler>(services =>
    new SqlCorePushTableHandler(services.GetRequiredService<ICoreDatabase>(), SyncTableNames.Providers, "SP_ClaimPushProviders"));
builder.Services.AddSingleton<ICorePushTableHandler>(services =>
    new SqlCorePushTableHandler(services.GetRequiredService<ICoreDatabase>(), SyncTableNames.Patients, "SP_ClaimPushPatients"));
builder.Services.AddSingleton<ICorePushTableHandler>(services =>
    new SqlCorePushTableHandler(services.GetRequiredService<ICoreDatabase>(), SyncTableNames.Appointments, "SP_ClaimPushAppointments"));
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
builder.Services.AddSingleton<ICoreFirstSyncSyncOrchestrator, CoreFirstSyncSyncOrchestrator>();
builder.Services.AddSingleton<ISyncEngine, ClinicPullSyncEngine>();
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
