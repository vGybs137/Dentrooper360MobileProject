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

public sealed class ClinicSyncEngineTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private static readonly Guid BatchId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task Pull_with_one_created_patient_applies_and_acks_core_id()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1")]),
        };
        var patients = new RecordingPatientApplicator();
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true);
        var tenant = TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun();

        var result = await engine.RunAsync(tenant, CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(0, result.FailedCount);
        var apply = Assert.Single(patients.Calls);
        Assert.Equal(CorePullPatientBatch.Create, apply.Operation);
        Assert.Equal("mobile-1", apply.MobileId);
        Assert.NotNull(api.LastAck);
        var ackCreated = Assert.Single(api.LastAck!.Created!);
        Assert.Equal("patients", ackCreated.Table);
        Assert.Equal("mobile-1", ackCreated.MobileId);
        Assert.Equal("core-mobile-1", ackCreated.CoreId);
    }

    [Fact]
    public async Task Pull_http_failure_does_not_apply_or_ack()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = new ClinicHttpResult<CorePullResponse>(false, 401, null, "Clinic API returned 401."),
        };
        var patients = new RecordingPatientApplicator();
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Contains("401", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(patients.Calls);
        Assert.Equal(0, api.AckCount);
    }

    [Fact]
    public async Task Empty_batch_succeeds_without_ack_and_still_runs_push()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(Guid.Empty),
        };
        var patients = new RecordingPatientApplicator();
        var push = new FakePushOrchestrator();
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true, pushOrchestrator: push);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(0, result.CreatedCount);
        Assert.Empty(patients.Calls);
        Assert.Equal(0, api.AckCount);
        Assert.Equal(1, push.HandleCount);
    }

    [Fact]
    public async Task Pull_http_failure_skips_push()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = new ClinicHttpResult<CorePullResponse>(false, 401, null, "Clinic API returned 401."),
        };
        var push = new FakePushOrchestrator();
        var engine = CreateEngine(
            directory.Path,
            api,
            new RecordingPatientApplicator(),
            clinicConfigured: true,
            pushOrchestrator: push);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal(0, push.HandleCount);
    }

    [Fact]
    public async Task Pull_row_failure_still_runs_push_and_keeps_failed_status()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1")]),
        };
        var patients = new RecordingPatientApplicator
        {
            ResultFor = row => new CorePullPatientApplyResult(
                row.MobileId,
                null,
                row.Operation,
                false,
                "CORE_REJECT",
                "row rejected"),
        };
        var push = new FakePushOrchestrator
        {
            Result = new CorePushSyncResult(true, false, null, 0, null, null),
        };
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true, pushOrchestrator: push);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("row rejected", result.ErrorMessage);
        Assert.Equal(1, push.HandleCount);
    }

    [Fact]
    public async Task Push_failure_after_successful_pull_fails_run()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(Guid.Empty),
        };
        var push = new FakePushOrchestrator
        {
            Result = new CorePushSyncResult(false, true, Guid.NewGuid(), 1, null, "push boom"),
        };
        var engine = CreateEngine(
            directory.Path,
            api,
            new RecordingPatientApplicator(),
            clinicConfigured: true,
            pushOrchestrator: push);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("push boom", result.ErrorMessage);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(1, push.HandleCount);
    }

    [Fact]
    public async Task Apply_row_failure_continues_and_acks_errors()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1"), Patient("mobile-2")]),
        };
        var patients = new RecordingPatientApplicator
        {
            ResultFor = row => row.MobileId == "mobile-1"
                ? new CorePullPatientApplyResult(row.MobileId, null, row.Operation, false, "CORE_REJECT", "row rejected")
                : new CorePullPatientApplyResult(row.MobileId, "core-mobile-2", row.Operation, true, null, null),
        };
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("row rejected", result.ErrorMessage);
        Assert.Equal(1, result.CreatedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(2, patients.Calls.Count);
        Assert.Equal(1, api.AckCount);
        var ackError = Assert.Single(api.LastAck!.Errors!);
        Assert.Equal("mobile-1", ackError.MobileId);
        Assert.Equal("CORE_REJECT", ackError.Code);
        var ackCreated = Assert.Single(api.LastAck.Created!);
        Assert.Equal("core-mobile-2", ackCreated.CoreId);
        Assert.Empty(api.LastAck.Conflicts ?? []);
    }

    [Fact]
    public async Task Apply_conflict_is_acked_separately_from_errors()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(BatchId, created: [Patient("mobile-1")]),
        };
        var patients = new RecordingPatientApplicator
        {
            ResultFor = row => new CorePullPatientApplyResult(row.MobileId, "15", row.Operation, false, "CONFLICT", "mobile id already bound"),
        };
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("mobile id already bound", result.ErrorMessage);
        Assert.Equal(0, result.CreatedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Empty(api.LastAck!.Created ?? []);
        Assert.Empty(api.LastAck.Errors ?? []);
        var conflict = Assert.Single(api.LastAck.Conflicts!);
        Assert.Equal("mobile-1", conflict.MobileId);
        Assert.Equal("15", conflict.CoreId);
        Assert.Equal("CONFLICT", conflict.Code);
    }

    [Fact]
    public async Task Tenant_without_stored_clinic_url_does_not_call_the_clinic()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi();
        var patients = new RecordingPatientApplicator();
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: false);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal("Clinic API is not configured.", result.ErrorMessage);
        Assert.Equal(0, api.PullCount);
    }

    [Fact]
    public async Task Non_guid_customer_does_not_call_http()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi();
        var patients = new RecordingPatientApplicator();
        var engine = CreateEngine(directory.Path, api, patients, clinicConfigured: true);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant("not-a-guid", "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("Clinic customer id is not a valid GUID.", result.ErrorMessage);
        Assert.Equal(0, api.PullCount);
    }

    [Fact]
    public async Task Pending_first_sync_runs_before_pull_and_push()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(Guid.Empty),
        };
        var sequence = new List<string>();
        api.Sequence = sequence;
        var firstSync = new RecordingFirstSyncOrchestrator(sequence, succeeded: true);
        var push = new RecordingPushOrchestrator(sequence);
        var engine = CreateEngine(
            directory.Path,
            api,
            clinicConfigured: true,
            pushOrchestrator: push,
            firstSyncStateStore: new PendingFirstSyncStateStore(),
            firstSyncOrchestrator: firstSync);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(["first-sync", "pull", "push"], sequence);
        Assert.Equal(1, firstSync.HandleCount);
        Assert.Equal(1, api.PullCount);
        Assert.Equal(1, push.HandleCount);
    }

    [Fact]
    public async Task Failed_first_sync_still_runs_pull_and_push()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(Guid.Empty),
        };
        var sequence = new List<string>();
        api.Sequence = sequence;
        var firstSync = new RecordingFirstSyncOrchestrator(sequence, succeeded: false, errorMessage: "first sync boom");
        var push = new RecordingPushOrchestrator(sequence);
        var photos = new RecordingPhotoSyncOrchestrator();
        var engine = CreateEngine(
            directory.Path,
            api,
            clinicConfigured: true,
            pushOrchestrator: push,
            firstSyncStateStore: new PendingFirstSyncStateStore(),
            firstSyncOrchestrator: firstSync,
            photoSyncOrchestrator: photos);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("first sync boom", result.ErrorMessage);
        Assert.Equal(["first-sync", "pull", "push"], sequence);
        Assert.Equal(1, firstSync.HandleCount);
        Assert.Equal(1, api.PullCount);
        Assert.Equal(1, push.HandleCount);
        Assert.Equal(0, photos.StartCount);
    }

    [Fact]
    public async Task Completed_first_sync_starts_photo_sync_and_still_runs_incremental_sync()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi
        {
            PullResult = Pull(Guid.Empty),
        };
        var push = new FakePushOrchestrator();
        var photos = new RecordingPhotoSyncOrchestrator();
        var engine = CreateEngine(
            directory.Path,
            api,
            clinicConfigured: true,
            pushOrchestrator: push,
            photoSyncOrchestrator: photos);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal(1, api.PullCount);
        Assert.Equal(1, push.HandleCount);
        Assert.Equal(1, photos.StartCount);
    }

    [Fact]
    public async Task Establishes_clinic_session_inside_the_tenant_runtime_scope()
    {
        using var directory = new TempConfigDirectory();
        var runtime = new TenantRuntimeAccessor();
        string? establishedBaseUrl = null;
        var session = new StubAuthSession { OnEstablish = () => establishedBaseUrl = runtime.Current?.Clinic.BaseUrl };
        var engine = CreateEngine(
            directory.Path,
            new FakeClinicApi { PullResult = Pull(Guid.Empty) },
            clinicConfigured: true,
            authSessionProvider: new StubAuthSessionProvider(session),
            runtime: runtime);

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal("https://clinic.example", establishedBaseUrl?.TrimEnd('/'));
    }

    [Fact]
    public async Task Failed_clinic_authentication_does_not_start_sync()
    {
        using var directory = new TempConfigDirectory();
        var api = new FakeClinicApi { PullResult = Pull(Guid.Empty) };
        var session = new StubAuthSession
        {
            EstablishResult = CoreAuthSessionResult.Failure("Clinic authentication is blocked (SESSION_REVOKED)."),
        };
        var engine = CreateEngine(
            directory.Path,
            api,
            clinicConfigured: true,
            authSessionProvider: new StubAuthSessionProvider(session));

        var result = await engine.RunAsync(
            TenantSyncContext.ForTenant(CustomerId.ToString(), "branch").BeginRun(),
            CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Contains("SESSION_REVOKED", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Equal(0, api.PullCount);
    }

    private static ClinicSyncEngine CreateEngine(
        string directory,
        IClinicApiClient api,
        ICorePullPatientApplicator? patients = null,
        ICorePullPersonApplicator? persons = null,
        ICorePullAppointmentApplicator? appointments = null,
        bool clinicConfigured = true,
        ICorePushSyncOrchestrator? pushOrchestrator = null,
        ICoreFirstSyncStateStore? firstSyncStateStore = null,
        ICoreFirstSyncOrchestrator? firstSyncOrchestrator = null,
        IPersonPhotoSyncOrchestrator? photoSyncOrchestrator = null,
        ITenantAuthSessionProvider? authSessionProvider = null,
        TenantRuntimeAccessor? runtime = null)
    {
        ICorePullTableHandler[] handlers =
        [
            new CorePullPersonTableHandler(
                persons ?? new RecordingPersonApplicator(),
                NullLogger<CorePullPersonTableHandler>.Instance),
            new CorePullPatientTableHandler(
                patients ?? new RecordingPatientApplicator(),
                NullLogger<CorePullPatientTableHandler>.Instance),
            new CorePullAppointmentTableHandler(
                appointments ?? new RecordingAppointmentApplicator(),
                NullLogger<CorePullAppointmentTableHandler>.Instance),
        ];

        if (clinicConfigured)
        {
            WriteClinicApiKey(directory);
        }

        var registration = new TenantRegistration(
            CustomerId.ToString("D"),
            "branch",
            Enabled: true,
            directory,
            "sql",
            "db",
            "login",
            clinicConfigured ? "https://clinic.example" : null);

        return new ClinicSyncEngine(
            new StaticRegistry(registration),
            new TenantClinicSettingsResolver(),
            new StubDatabaseFactory(),
            authSessionProvider ?? new StubAuthSessionProvider(),
            runtime ?? new TenantRuntimeAccessor(),
            firstSyncStateStore ?? new CompletedFirstSyncStateStore(),
            firstSyncOrchestrator ?? new NoOpFirstSyncOrchestrator(),
            new CorePullSyncOrchestrator(api, handlers, NullLogger<CorePullSyncOrchestrator>.Instance),
            new CoreAckSyncOrchestrator(api, NullLogger<CoreAckSyncOrchestrator>.Instance),
            pushOrchestrator ?? new FakePushOrchestrator(),
            photoSyncOrchestrator ?? new NoOpPersonPhotoSyncOrchestrator(),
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

    private sealed class RecordingPhotoSyncOrchestrator : IPersonPhotoSyncOrchestrator
    {
        public int StartCount { get; private set; }

        public Task StartAsync(TenantRegistration registration, Guid customerId, CancellationToken cancellationToken)
        {
            StartCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class CompletedFirstSyncStateStore : ICoreFirstSyncStateStore
    {
        public CoreFirstSyncState Read(TenantRegistration registration) =>
            new() { Status = CoreFirstSyncStatus.Completed };

        public void Write(TenantRegistration registration, CoreFirstSyncState state)
        {
        }
    }

    private sealed class PendingFirstSyncStateStore : ICoreFirstSyncStateStore
    {
        public CoreFirstSyncState Read(TenantRegistration registration) =>
            new() { Status = CoreFirstSyncStatus.Pending };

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

    private sealed class RecordingFirstSyncOrchestrator(
        List<string> sequence,
        bool succeeded,
        string? errorMessage = null) : ICoreFirstSyncOrchestrator
    {
        public int HandleCount { get; private set; }

        public Task<CoreFirstSyncResult> HandleAsync(
            TenantRegistration registration,
            Guid customerId,
            CancellationToken cancellationToken)
        {
            HandleCount++;
            sequence.Add("first-sync");
            return Task.FromResult(
                new CoreFirstSyncResult(succeeded, HasChanges: succeeded, PostedCount: succeeded ? 1 : 0, null, errorMessage));
        }
    }

    private sealed class RecordingPushOrchestrator(List<string> sequence) : ICorePushSyncOrchestrator
    {
        public CorePushSyncResult Result { get; init; } =
            new(true, false, null, 0, null, null);

        public int HandleCount { get; private set; }

        public Task<CorePushSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken)
        {
            HandleCount++;
            sequence.Add("push");
            return Task.FromResult(Result);
        }
    }

    private static ClinicHttpResult<CorePullResponse> Pull(Guid batchId, IReadOnlyList<JsonElement>? created = null) =>
        new(
            true,
            200,
            new CorePullResponse
            {
                CustomerId = CustomerId,
                BatchId = batchId,
                Changes =
                {
                    ["patients"] = new SyncTableChanges { Created = [.. created ?? []] },
                },
            },
            null);

    private static JsonElement Patient(string mobileId)
    {
        using var document = JsonDocument.Parse($$"""{"mobile_id":"{{mobileId}}"}""");
        return document.RootElement.Clone();
    }

    private sealed class StaticRegistry(TenantRegistration registration) : ITenantRegistry
    {
        public IReadOnlyList<TenantRegistration> GetEnabledTenants() => [registration];

        public IReadOnlyList<TenantRegistration> GetAllTenants() => [registration];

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

    private sealed class StubAuthSessionProvider(ICoreAuthSessionService? session = null) : ITenantAuthSessionProvider
    {
        private readonly ICoreAuthSessionService _session = session ?? new StubAuthSession();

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

    private sealed class StubAuthSession : ICoreAuthSessionService
    {
        public Action? OnEstablish { get; init; }

        public CoreAuthSessionResult EstablishResult { get; init; } = CoreAuthSessionResult.Success();

        public bool HasSession { get; private set; }

        public Task<CoreAuthSessionResult> EstablishAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken)
        {
            OnEstablish?.Invoke();
            HasSession = EstablishResult.Succeeded;
            return Task.FromResult(EstablishResult);
        }

        public Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken) =>
            Task.FromResult(CoreAuthTokenResult.Success("access-token", CustomerId));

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

    private sealed class FakePushOrchestrator : ICorePushSyncOrchestrator
    {
        public CorePushSyncResult Result { get; init; } =
            new(true, false, null, 0, null, null);

        public int HandleCount { get; private set; }

        public Task<CorePushSyncResult> HandleAsync(Guid customerId, CancellationToken cancellationToken)
        {
            HandleCount++;
            return Task.FromResult(Result);
        }
    }

    private sealed class FakeClinicApi : IClinicApiClient
    {
        public ClinicHttpResult<CorePullResponse> PullResult { get; init; } =
            new(true, 200, new CorePullResponse(), null);

        public bool BlockPullUntilCancelled { get; init; }

        public TaskCompletionSource PullStarted { get; } = new();

        public List<string>? Sequence { get; set; }

        public CoreAckRequest? LastAck { get; private set; }

        public int PullCount { get; private set; }

        public int AckCount { get; private set; }

        public async Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken)
        {
            PullCount++;
            Sequence?.Add("pull");
            PullStarted.TrySetResult();
            if (BlockPullUntilCancelled)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return PullResult;
        }

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<CorePushResponse>(true, 200, new CorePushResponse(), null));

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
            CoreFirstSyncRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<CoreFirstSyncResponse>(true, 200, new CoreFirstSyncResponse(), null));

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken)
        {
            AckCount++;
            LastAck = request;
            return Task.FromResult(new ClinicHttpResult<CoreAckResponse>(true, 200, new CoreAckResponse(), null));
        }
    }

    private sealed class RecordingPatientApplicator : ICorePullPatientApplicator
    {
        public List<CorePullPatientRow> Calls { get; } = [];

        public Func<CorePullPatientRow, CorePullPatientApplyResult>? ResultFor { get; init; }

        public Task<CorePullPatientApplyResult> ApplyAsync(
            Guid customerId,
            CorePullPatientRow row,
            CancellationToken cancellationToken)
        {
            Calls.Add(row);
            return Task.FromResult(
                ResultFor?.Invoke(row)
                ?? new CorePullPatientApplyResult(
                    row.MobileId,
                    row.CoreId ?? "core-" + row.MobileId,
                    row.Operation,
                    true,
                    null,
                    null));
        }
    }

    private sealed class RecordingAppointmentApplicator : ICorePullAppointmentApplicator
    {
        public Task<CorePullAppointmentApplyResult> ApplyAsync(
            Guid customerId,
            CorePullAppointmentRow row,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CorePullAppointmentApplyResult(
                row.MobileId,
                row.CoreId ?? "core-" + row.MobileId,
                row.Operation,
                true,
                null,
                null));
    }

    private sealed class RecordingPersonApplicator : ICorePullPersonApplicator
    {
        public List<CorePullPersonRow> Calls { get; } = [];

        public Func<CorePullPersonRow, CorePullPersonApplyResult>? ResultFor { get; init; }

        public Task<CorePullPersonApplyResult> ApplyAsync(
            Guid customerId,
            CorePullPersonRow row,
            CancellationToken cancellationToken)
        {
            Calls.Add(row);
            return Task.FromResult(
                ResultFor?.Invoke(row)
                ?? new CorePullPersonApplyResult(
                    row.MobileId,
                    row.CoreId ?? "core-" + row.MobileId,
                    row.Operation,
                    true,
                    null,
                    null));
        }
    }
}
