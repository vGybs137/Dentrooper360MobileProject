using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Configuration.Tenant;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Sync;
using Dentrooper360SyncService.Worker.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;
using Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Context;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Orchestration;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Tenant;
using Dentrooper360SyncService.Worker.Tenant;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class MultiTenantIsolationTests
{
    private static readonly Guid LicensedCustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private static readonly Guid OtherCustomerId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid BatchId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Fact]
    public async Task Engine_maps_on_prem_provisional_customer_to_single_registration()
    {
        using var directory = new TempConfigDirectory();
        var registry = new StaticRegistry(
            Registration("on-premise", directory.Path, "https://clinic.example/"));
        var runtime = new TenantRuntimeAccessor();
        var capturing = new CapturingPatientApplicator(runtime);
        var api = new FakeClinicApi(runtime)
        {
            PullResult = Pull(LicensedCustomerId, BatchId, created: [Patient("mobile-1")]),
        };

        var engine = CreateEngine(registry, directory.Path, api, capturing, runtime);
        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(LicensedCustomerId.ToString("D"), "dentrooper360").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(1, api.PullCount);
        Assert.Equal("on-premise", Assert.Single(api.RegistrationCustomerIds));
        Assert.Empty(capturing.RegistrationCustomerIds);
    }

    [Fact]
    public async Task Engine_does_not_fall_through_to_another_tenant_when_customer_is_unknown()
    {
        using var directory = new TempConfigDirectory();
        var registry = new StaticRegistry(
            Registration(LicensedCustomerId.ToString("D"), directory.Path, "https://a.example/"),
            Registration(OtherCustomerId.ToString("D"), directory.Path, "https://b.example/"));
        var api = new FakeClinicApi();
        var engine = CreateEngine(registry, directory.Path, api);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(Guid.NewGuid().ToString("D"), "prod").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("No tenant registration was found for the sync run.", result.ErrorMessage);
        Assert.Equal(0, api.PullCount);
    }

    [Fact]
    public async Task Engine_does_not_map_a_licensed_customer_onto_a_different_single_tenant()
    {
        using var directory = new TempConfigDirectory();
        var registry = new StaticRegistry(
            Registration(OtherCustomerId.ToString("D"), directory.Path, "https://other.example/"));
        var api = new FakeClinicApi();
        var engine = CreateEngine(registry, directory.Path, api);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(LicensedCustomerId.ToString("D"), "prod").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("No tenant registration was found for the sync run.", result.ErrorMessage);
        Assert.Equal(0, api.PullCount);
    }

    [Fact]
    public async Task Engine_binds_tenant_runtime_only_for_the_duration_of_the_run()
    {
        using var directory = new TempConfigDirectory();
        var runtime = new TenantRuntimeAccessor();
        var capturing = new CapturingPatientApplicator(runtime);
        var api = new FakeClinicApi(runtime)
        {
            PullResult = Pull(LicensedCustomerId, BatchId, created: [Patient("mobile-1")]),
        };
        var engine = CreateEngine(
            new StaticRegistry(Registration(LicensedCustomerId.ToString("D"), directory.Path, "https://clinic.example/")),
            directory.Path,
            api,
            capturing,
            runtime);

        Assert.Null(runtime.Current);
        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(LicensedCustomerId.ToString("D"), "prod").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.NotEmpty(api.RegistrationCustomerIds);
        Assert.All(api.RegistrationCustomerIds, id => Assert.Equal(LicensedCustomerId.ToString("D"), id));
        Assert.Empty(capturing.RegistrationCustomerIds);
        Assert.Null(runtime.Current);
    }

    [Fact]
    public void Tenant_runtime_accessor_restores_prior_scope_on_dispose()
    {
        var accessor = new TenantRuntimeAccessor();
        var outer = CreateRuntime("outer");
        var inner = CreateRuntime("inner");

        using (accessor.Begin(outer))
        {
            Assert.Equal("outer", accessor.Current!.Registration.CustomerId);
            using (accessor.Begin(inner))
            {
                Assert.Equal("inner", accessor.Current!.Registration.CustomerId);
            }

            Assert.Equal("outer", accessor.Current!.Registration.CustomerId);
        }

        Assert.Null(accessor.Current);
    }

    [Fact]
    public async Task Tenant_runtime_accessor_is_isolated_across_concurrent_async_flows()
    {
        var accessor = new TenantRuntimeAccessor();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = Task.Run(async () =>
        {
            using (accessor.Begin(CreateRuntime("first")))
            {
                started.TrySetResult();
                await release.Task;
                return accessor.Current!.Registration.CustomerId;
            }
        });

        await started.Task;
        using (accessor.Begin(CreateRuntime("second")))
        {
            Assert.Equal("second", accessor.Current!.Registration.CustomerId);
            release.TrySetResult();
            Assert.Equal("first", await first);
            Assert.Equal("second", accessor.Current!.Registration.CustomerId);
        }

        Assert.Null(accessor.Current);
    }

    [Fact]
    public async Task Tenant_scoped_database_requires_an_active_runtime()
    {
        var accessor = new TenantRuntimeAccessor();
        var database = new TenantScopedCoreDatabase(accessor);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            database.ExecuteAsync((_, _) => Task.FromResult(1), CancellationToken.None));

        Assert.Contains("No tenant runtime is active", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Deployment_registry_on_premise_uses_root_layout_without_tenants_index()
    {
        using var root = new TempTenantRoot(createLayout: false);
        var customerId = Guid.NewGuid();
        File.WriteAllText(
            Path.Combine(root.Path, InstalledServiceSettings.ConfigFileName),
            JsonSerializer.Serialize(new
            {
                deploymentMode = "OnPremise",
                server = "local\\sql",
                database = "ClinicCore",
                runtimeSqlLogin = "sync_user",
                clinicCustomerId = customerId.ToString("D"),
            }));

        var deployment = new ServiceDeployment(new ConfigurationBuilder().Build(), root.Path);
        using var registry = new DeploymentTenantRegistry(deployment, NullLoggerFactory.Instance, root.Path);

        var enabled = Assert.Single(registry.GetEnabledTenants());
        Assert.Equal(customerId.ToString("D"), enabled.CustomerId);
        Assert.Equal(root.Path, enabled.ConfigDirectory);
        Assert.False(File.Exists(TenantLayout.TenantsIndexPath(root.Path)));
    }

    [Fact]
    public async Task Clinic_api_client_uses_tenant_runtime_base_url_and_api_key()
    {
        var handler = new CaptureRequestHandler();
        var factory = new StubHttpClientFactory(handler);
        var emptyConfigDirectory = Path.Combine(Path.GetTempPath(), "Dentrooper360SyncService.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(emptyConfigDirectory);
        var hostSettings = new ClinicSettings(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Clinic:BaseUrl"] = "https://host.example/",
                    ["Clinic:ApiKey"] = "host-key",
                })
                .Build(),
            emptyConfigDirectory);
        var runtime = new TenantRuntimeAccessor();
        var client = new ClinicApiClient(factory, hostSettings, runtime);

        using (runtime.Begin(CreateRuntime(
                   "tenant-a",
                   clinicApiUrl: "https://tenant.example/",
                   apiKey: "tenant-key")))
        {
            await client.VerifyCustomerAsync(LicensedCustomerId, "prod", "installation-a", apiKey: null, CancellationToken.None);
        }

        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://tenant.example/api/auth/verify-customer", request.Path);
        Assert.Equal("tenant-key", request.ApiKey);
    }

    [Fact]
    public async Task Clinic_api_client_refuses_authenticated_request_without_tenant_runtime()
    {
        var handler = new CaptureRequestHandler();
        var client = new ClinicApiClient(
            new StubHttpClientFactory(handler),
            HostSettings(),
            new TenantRuntimeAccessor());

        var result = await client.PullAsync(
            new CorePullRequest { CustomerId = LicensedCustomerId.ToString() },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Clinic_api_client_refuses_token_issued_for_another_customer()
    {
        var handler = new CaptureRequestHandler();
        var runtime = new TenantRuntimeAccessor();
        var client = new ClinicApiClient(new StubHttpClientFactory(handler), HostSettings(), runtime);
        var otherCustomer = Guid.Parse("0b9c2d4e-1111-4a2b-8c3d-5e6f7a8b9c0d");

        using (runtime.Begin(CreateRuntime("tenant-a", authSession: new StubAuthSession(otherCustomer))))
        {
            var result = await client.PullAsync(
                new CorePullRequest { CustomerId = LicensedCustomerId.ToString() },
                CancellationToken.None);

            Assert.False(result.Succeeded);
        }

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Clinic_api_client_uses_each_tenant_session_for_concurrent_requests()
    {
        var customerA = Guid.Parse("aaaaaaaa-1111-4a2b-8c3d-5e6f7a8b9c0d");
        var customerB = Guid.Parse("bbbbbbbb-2222-4a2b-8c3d-5e6f7a8b9c0d");
        var handler = new BearerCaptureHandler();
        var runtime = new TenantRuntimeAccessor();
        var client = new ClinicApiClient(new StubHttpClientFactory(handler), HostSettings(), runtime);

        async Task<bool> PullAs(Guid customerId, string token)
        {
            using (runtime.Begin(CreateRuntime(
                       customerId.ToString("D"),
                       authSession: new StubAuthSession(customerId, token))))
            {
                await Task.Yield();
                var result = await client.PullAsync(
                    new CorePullRequest { CustomerId = customerId.ToString("D") },
                    CancellationToken.None);
                return result.Succeeded;
            }
        }

        var results = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(index =>
                index % 2 == 0 ? PullAs(customerA, "token-a") : PullAs(customerB, "token-b")));

        Assert.All(results, Assert.True);
        Assert.Equal(20, handler.Requests.Count);
        Assert.All(handler.Requests, request =>
            Assert.Equal(
                request.CustomerId == customerA.ToString("D") ? "token-a" : "token-b",
                request.Bearer));
    }

    private static ClinicSettings HostSettings()
    {
        var emptyConfigDirectory = Path.Combine(Path.GetTempPath(), "Dentrooper360SyncService.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(emptyConfigDirectory);
        return new ClinicSettings(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Clinic:BaseUrl"] = "https://host.example/",
                    ["Clinic:ApiKey"] = "host-key",
                })
                .Build(),
            emptyConfigDirectory);
    }

    private static ClinicSyncEngine CreateEngine(
        ITenantRegistry registry,
        string directory,
        IClinicApiClient api,
        ICorePullPatientApplicator? patients = null,
        ITenantRuntimeAccessor? runtime = null)
    {
        ICorePullTableHandler[] handlers =
        [
            new CorePullPersonTableHandler(new NoOpPersonApplicator(), NullLogger<CorePullPersonTableHandler>.Instance),
            new CorePullPatientTableHandler(
                patients ?? new CapturingPatientApplicator(runtime ?? new TenantRuntimeAccessor()),
                NullLogger<CorePullPatientTableHandler>.Instance),
            new CorePullAppointmentTableHandler(new NoOpAppointmentApplicator(), NullLogger<CorePullAppointmentTableHandler>.Instance),
        ];

        WriteClinicApiKey(directory);

        return new ClinicSyncEngine(
            registry,
            new TenantClinicSettingsResolver(),
            new StubDatabaseFactory(),
            new StubAuthSessionProvider(),
            runtime ?? new TenantRuntimeAccessor(),
            new CompletedFirstSyncStateStore(),
            new NoOpFirstSyncOrchestrator(),
            new CorePullSyncOrchestrator(api, handlers, NullLogger<CorePullSyncOrchestrator>.Instance),
            new CoreAckSyncOrchestrator(api, NullLogger<CoreAckSyncOrchestrator>.Instance),
            new NoOpPushOrchestrator(),
            new NoOpPersonPhotoSyncOrchestrator(),
            NullLogger<ClinicSyncEngine>.Instance);
    }

    private static void WriteClinicApiKey(string directory)
    {
        var protectedKey = ProtectedData.Protect(
            Encoding.UTF8.GetBytes("test-clinic-key"),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(
            Path.Combine(directory, InstalledServiceSettings.ClinicApiSecretFileName),
            protectedKey);
    }

    private sealed class CompletedFirstSyncStateStore : ICoreFirstSyncStateStore
    {
        public CoreFirstSyncState Read(TenantRegistration registration) =>
            new() { Status = CoreFirstSyncStatus.Completed };

        public void Write(TenantRegistration registration, CoreFirstSyncState state)
        {
        }
    }

    private sealed class NoOpFirstSyncOrchestrator : ICoreFirstSyncOrchestrator
    {
        public Task<CoreFirstSyncResult> HandleAsync(
            TenantRegistration registration,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CoreFirstSyncResult(true, false, 0, null, null));
    }

    private sealed class NoOpPushOrchestrator : ICorePushSyncOrchestrator
    {
        public Task<CorePushSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken) =>
            Task.FromResult(new CorePushSyncResult(true, false, null, 0, null, null));
    }

    private static TenantRegistration Registration(string customerId, string directory, string? clinicApiUrl) =>
        new(customerId, "prod", Enabled: true, directory, "sql", "db", "login", clinicApiUrl);

    private static TenantRuntime CreateRuntime(
        string customerId,
        string? clinicApiUrl = "https://clinic.example/",
        string? apiKey = "api-key",
        ICoreAuthSessionService? authSession = null) =>
        new(
            Registration(customerId, @"C:\tenants\" + customerId, clinicApiUrl),
            new TenantClinicSettings(clinicApiUrl, apiKey, InstalledServiceSettings.TryParseGuid(customerId)),
            CoreDatabase.FromConnectionString(
                "Server=localhost;Database=stub;User ID=stub;Password=stub;Encrypt=True;TrustServerCertificate=True"),
            authSession ?? new StubAuthSession());

    private static ClinicHttpResult<CorePullResponse> Pull(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<JsonElement>? created = null) =>
        new(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = customerId,
                BatchId = batchId,
                Changes =
                {
                    ["patients"] = new SyncTableChanges { Created = [.. created ?? []] },
                },
            },
            null);

    private static JsonElement Patient(string mobileId)
    {
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}","operator_core_id":"43","operation_id":"11111111-1111-1111-1111-111111111111"}""");
        return document.RootElement.Clone();
    }

    private sealed class StaticRegistry(params TenantRegistration[] tenants) : ITenantRegistry
    {
        public IReadOnlyList<TenantRegistration> GetEnabledTenants() => tenants;

        public IReadOnlyList<TenantRegistration> GetAllTenants() => tenants;

        public void Reload()
        {
        }
    }

    private sealed class StubDatabaseFactory : ITenantCoreDatabaseFactory
    {
        public CoreDatabase GetDatabase(TenantRegistration tenant) =>
            CoreDatabase.FromConnectionString(
                "Server=localhost;Database=stub;User ID=stub;Password=stub;Encrypt=True;TrustServerCertificate=True");

        public void Invalidate(string customerId)
        {
        }

        public void InvalidateAll()
        {
        }
    }

    private sealed class StubAuthSessionProvider : ITenantAuthSessionProvider
    {
        private readonly ICoreAuthSessionService _session = new StubAuthSession();

        public ICoreAuthSessionService GetOrCreate(TenantRegistration tenant) => _session;

        public bool TryGet(string customerId, out ICoreAuthSessionService? session)
        {
            session = _session;
            return true;
        }

        public void Remove(string customerId)
        {
        }

        public void Clear()
        {
        }
    }

    private sealed class StubAuthSession(Guid? customerId = null, string accessToken = "access-token") : ICoreAuthSessionService
    {
        public bool HasSession { get; private set; }

        public Task<CoreAuthSessionResult> EstablishAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken)
        {
            HasSession = true;
            return Task.FromResult(CoreAuthSessionResult.Success());
        }

        public Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken) =>
            Task.FromResult(CoreAuthTokenResult.Success(accessToken, customerId ?? LicensedCustomerId));

        public Task<CoreAuthTokenResult> RenewAfterRejectionAsync(
            string rejectedAccessToken,
            IReadOnlyList<string> errorCodes,
            CancellationToken cancellationToken) =>
            Task.FromResult(CoreAuthTokenResult.Failure("not renewed"));

        public void Invalidate() => HasSession = false;

        public string? InvalidateAndTakeRefreshToken()
        {
            Invalidate();
            return null;
        }
    }

    private sealed class CapturingPatientApplicator(ITenantRuntimeAccessor runtime) : ICorePullPatientApplicator
    {
        public List<string> RegistrationCustomerIds { get; } = [];

        public Task<CorePullPatientApplyResult> ApplyAsync(
            Guid customerId,
            CorePullPatientRow row,
            CancellationToken cancellationToken)
        {
            RegistrationCustomerIds.Add(runtime.Current?.Registration.CustomerId ?? "<none>");
            return Task.FromResult(new CorePullPatientApplyResult(
                row.MobileId,
                "core-" + row.MobileId,
                row.Operation,
                true,
                null,
                null));
        }
    }

    private sealed class NoOpPersonApplicator : ICorePullPersonApplicator
    {
        public Task<CorePullPersonApplyResult> ApplyAsync(
            Guid customerId,
            CorePullPersonRow row,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CorePullPersonApplyResult(row.MobileId, "core", row.Operation, true, null, null));
    }

    private sealed class NoOpAppointmentApplicator : ICorePullAppointmentApplicator
    {
        public Task<CorePullAppointmentApplyResult> ApplyAsync(
            Guid customerId,
            CorePullAppointmentRow row,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CorePullAppointmentApplyResult(row.MobileId, "core", row.Operation, true, null, null));
    }

    private sealed class FakeClinicApi(ITenantRuntimeAccessor? runtime = null) : IClinicApiClient
    {
        public ClinicHttpResult<CorePullResponse> PullResult { get; init; } =
            new(true, 200, new CorePullResponse(), null);

        public int PullCount { get; private set; }

        public List<string> RegistrationCustomerIds { get; } = [];

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<CorePushResponse>(true, 200, new CorePushResponse(), null));

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken)
        {
            PullCount++;
            RegistrationCustomerIds.Add(runtime?.Current?.Registration.CustomerId ?? "<none>");
            return Task.FromResult(PullResult);
        }

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
            CoreFirstSyncRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<CoreFirstSyncResponse>(true, 200, new CoreFirstSyncResponse(), null));

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<CoreAckResponse>(true, 200, new CoreAckResponse(), null));
    }

    private sealed class BearerCaptureHandler : HttpMessageHandler
    {
        private readonly object _sync = new();

        public List<(string? CustomerId, string? Bearer)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            var customerId = body.RootElement.GetProperty("customer_id").GetString();
            lock (_sync)
            {
                Requests.Add((customerId, request.Headers.Authorization?.Parameter));
            }

            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"success\":true,\"data\":{\"customerId\":\"" + customerId + "\",\"changes\":{}}}",
                    System.Text.Encoding.UTF8,
                    "application/json"),
            };
        }
    }

    private sealed class CaptureRequestHandler : HttpMessageHandler
    {
        public List<(string Path, string? ApiKey)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.TryGetValues("X-Api-Key", out var keys);
            Requests.Add((request.RequestUri!.GetLeftPart(UriPartial.Path), keys?.FirstOrDefault()));
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"success":true,"data":{"accessToken":"a","refreshToken":"r","expiresAt":"2099-01-01T00:00:00Z"}}""",
                    System.Text.Encoding.UTF8,
                    "application/json"),
            });
        }
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
