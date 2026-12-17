using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class PersonPhotoSyncTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private static readonly TenantRegistration Registration = new(
        CustomerId.ToString("D"),
        "branch",
        Enabled: true,
        @"C:\tenants\test",
        "sql",
        "db",
        "login",
        "https://clinic.example");

    [Fact]
    public void Photo_sql_timeout_is_shorter_than_the_loop_budget()
    {
        Assert.True(TimeSpan.FromSeconds(SqlPersonPhotoReader.CommandTimeoutSeconds) < PersonPhotoSyncOrchestrator.Budget);
    }

    [Fact]
    public void Plan_keeps_a_batch_under_four_megabytes_and_tracks_oversized_images()
    {
        byte[] oversized = new byte[PersonPhotoBatchPlanner.MaxSinglePhotoBytes + 1];
        byte[] small = [1, 2, 3];
        var plan = PersonPhotoBatchPlanner.Plan(
        [
            new PersonPhotoCandidate("1", oversized),
            new PersonPhotoCandidate("2", small),
        ]);

        Assert.Equal(["1"], plan.UnresolvedPersonIds);
        var sent = Assert.Single(plan.ToSend);
        Assert.Equal("2", sent.PersonId);
        Assert.Equal(Convert.ToBase64String(small), sent.Base64Photo);
        Assert.Equal("2", plan.AdvanceToPersonId);
        Assert.True(sent.Base64Photo.Length <= PersonPhotoBatchPlanner.MaxBatchBytes);
    }

    [Fact]
    public void Plan_accepts_one_image_at_the_encoded_limit_and_does_not_send_a_larger_one_alone()
    {
        byte[] fits = new byte[PersonPhotoBatchPlanner.MaxSinglePhotoBytes];
        var accepted = PersonPhotoBatchPlanner.Plan([new PersonPhotoCandidate("1", fits)]);
        var sent = Assert.Single(accepted.ToSend);
        Assert.Empty(accepted.UnresolvedPersonIds);
        Assert.True(sent.Base64Photo.Length <= PersonPhotoBatchPlanner.MaxBatchBytes);

        byte[] tooLarge = new byte[PersonPhotoBatchPlanner.MaxSinglePhotoBytes + 1];
        var rejected = PersonPhotoBatchPlanner.Plan([new PersonPhotoCandidate("9", tooLarge)]);
        Assert.Empty(rejected.ToSend);
        Assert.Equal(["9"], rejected.UnresolvedPersonIds);
    }

    [Fact]
    public async Task Start_does_not_advance_when_the_batch_is_not_acknowledged()
    {
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([1, 2, 3]);
        var api = new PhotoClinicApi
        {
            Result = new ClinicHttpResult<PersonPhotoSyncResponse>(false, 500, null, "rejected"),
        };
        var orchestrator = new PersonPhotoSyncOrchestrator(
            reader,
            store,
            api,
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(PhotoSyncStatus.Failed, store.State.Status);
        Assert.Null(store.State.LastPersonId);
        Assert.Equal(1, api.Calls);
    }

    [Fact]
    public async Task Start_resumes_after_the_last_acknowledged_person_and_completes()
    {
        var store = new MemoryPhotoStateStore
        {
            State = new PhotoSyncState { Status = PhotoSyncStatus.Failed, LastPersonId = "2" },
        };
        var reader = new ScriptedPhotoReader([3]);
        var api = new PhotoClinicApi();
        var orchestrator = new PersonPhotoSyncOrchestrator(
            reader,
            store,
            api,
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(["2", "3"], reader.AfterKeys);
        Assert.Equal(PhotoSyncStatus.Completed, store.State.Status);
        Assert.Equal("3", store.State.LastPersonId);
        Assert.Equal("3", Assert.Single(api.Requests).Photos[0].CoreId);
    }

    [Fact]
    public async Task Start_marks_incomplete_when_an_oversized_photo_was_not_sent()
    {
        var store = new MemoryPhotoStateStore
        {
            State = new PhotoSyncState
            {
                Status = PhotoSyncStatus.InProgress,
                UnresolvedPersonIds = ["9"],
            },
        };
        var reader = new ScriptedPhotoReader();
        var orchestrator = new PersonPhotoSyncOrchestrator(
            reader,
            store,
            new PhotoClinicApi(),
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(PhotoSyncStatus.Incomplete, store.State.Status);
        Assert.Equal(["9"], store.State.UnresolvedPersonIds);
    }

    [Fact]
    public async Task Start_records_one_invalid_photo_and_continues_through_the_valid_photos()
    {
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([1, 2, 3]);
        var logs = new ListLogger();
        var api = new PhotoClinicApi
        {
            Result = Success(
                applied: 2,
                new ClinicApiError
                {
                    Code = "PERSON_PHOTO_NOT_FOUND",
                    CoreId = "1",
                    Message = "Person with core_id '1' does not exist for this clinic.",
                }),
        };
        var orchestrator = new PersonPhotoSyncOrchestrator(reader, store, api, logs);

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal("3", store.State.LastPersonId);
        Assert.Equal(PhotoSyncStatus.Incomplete, store.State.Status);
        var unresolved = Assert.Single(store.State.UnresolvedPhotos);
        Assert.Equal("1", unresolved.PersonId);
        Assert.Contains("PERSON_PHOTO_NOT_FOUND", unresolved.Reason, StringComparison.Ordinal);
        Assert.NotNull(unresolved.LastAttemptAt);
        Assert.Equal(unresolved.LastAttemptAt.Value.Add(PersonPhotoSyncOrchestrator.UnresolvedRetryCooldown), unresolved.NextRetryAt);
        Assert.Contains("2", Assert.Single(api.Requests).Photos.Select(photo => photo.CoreId));
        Assert.Contains("3", api.Requests[0].Photos.Select(photo => photo.CoreId));
        Assert.Contains(logs.Messages, message =>
            message.Contains(CustomerId.ToString("D"), StringComparison.OrdinalIgnoreCase) &&
            message.Contains("person 1", StringComparison.OrdinalIgnoreCase) &&
            message.Contains("PERSON_PHOTO_NOT_FOUND", StringComparison.Ordinal) &&
            message.Contains("does not exist", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Start_records_every_invalid_photo_in_one_batch()
    {
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([4, 5, 6]);
        var api = new PhotoClinicApi
        {
            Result = Success(
                applied: 1,
                new ClinicApiError { Code = "PERSON_PHOTO_NOT_FOUND", CoreId = "4", Message = "missing 4" },
                new ClinicApiError { Code = "PERSON_PHOTO_INVALID", CoreId = "6", Message = "invalid 6" }),
        };

        await new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
            .StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal("6", store.State.LastPersonId);
        Assert.Equal(PhotoSyncStatus.Incomplete, store.State.Status);
        Assert.Equal(["4", "6"], store.State.UnresolvedPersonIds);
        Assert.Contains("PERSON_PHOTO_NOT_FOUND", store.State.UnresolvedPhotos[0].Reason, StringComparison.Ordinal);
        Assert.Contains("PERSON_PHOTO_INVALID", store.State.UnresolvedPhotos[1].Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unresolved_photo_is_not_requested_again_until_its_cooldown_expires()
    {
        var now = new DateTimeOffset(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([8, 9]);
        var api = new PhotoClinicApi
        {
            Result = Success(
                applied: 1,
                new ClinicApiError { Code = "PERSON_PHOTO_NOT_FOUND", CoreId = "8", Message = "missing 8" }),
        };
        var orchestrator = new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
        {
            Clock = () => now,
        };

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);
        int callsAfterDiscovery = api.Calls;

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(callsAfterDiscovery, api.Calls);
        Assert.Equal(0, reader.ReadByIdCalls);
        Assert.Equal(PhotoSyncStatus.Incomplete, store.State.Status);
        Assert.Equal(now, store.State.UnresolvedPhotos[0].LastAttemptAt);
        Assert.Equal(now.AddMinutes(30), store.State.UnresolvedPhotos[0].NextRetryAt);
    }

    [Fact]
    public async Task Unresolved_photo_is_sent_again_after_thirty_minutes_and_removed_when_it_succeeds()
    {
        var now = new DateTimeOffset(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([8, 9]);
        var api = new PhotoClinicApi
        {
            Result = Success(
                applied: 1,
                new ClinicApiError { Code = "PERSON_PHOTO_NOT_FOUND", CoreId = "8", Message = "missing 8" }),
        };
        var orchestrator = new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
        {
            Clock = () => now,
        };

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        now = now.AddMinutes(30);
        api.Result = Success(applied: 1);
        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(1, reader.ReadByIdCalls);
        Assert.Contains(api.Requests, request => request.Photos.Any(photo => photo.CoreId == "8"));
        Assert.Equal(PhotoSyncStatus.Completed, store.State.Status);
        Assert.Empty(store.State.UnresolvedPhotos);
        Assert.Equal("9", store.State.LastPersonId);
    }

    [Fact]
    public async Task Repeated_permanent_failure_moves_the_retry_forward_another_thirty_minutes()
    {
        var now = new DateTimeOffset(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([8, 9]);
        var permanent = Success(
            applied: 0,
            new ClinicApiError { Code = "PERSON_PHOTO_NOT_FOUND", CoreId = "8", Message = "missing 8" });
        var api = new PhotoClinicApi { Result = permanent };
        var orchestrator = new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
        {
            Clock = () => now,
        };

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        now = now.AddMinutes(30);
        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        var unresolved = Assert.Single(store.State.UnresolvedPhotos);
        Assert.Equal("8", unresolved.PersonId);
        Assert.Equal(now, unresolved.LastAttemptAt);
        Assert.Equal(now.AddMinutes(30), unresolved.NextRetryAt);
        Assert.Equal(PhotoSyncStatus.Incomplete, store.State.Status);
        Assert.Equal("9", store.State.LastPersonId);

        int reads = reader.ReadByIdCalls;
        int calls = api.Calls;
        now = now.AddMinutes(1);
        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(reads, reader.ReadByIdCalls);
        Assert.Equal(calls, api.Calls);
    }

    [Fact]
    public async Task Restart_keeps_retry_timestamps_and_does_not_send_until_they_are_due()
    {
        var now = new DateTimeOffset(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
        string directory = Path.Combine(Path.GetTempPath(), "photo-sync-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var registration = RegistrationIn(directory);
        var store = new FilePhotoSyncStateStore();
        var reader = new ScriptedPhotoReader([8, 9]);
        var api = new PhotoClinicApi
        {
            Result = Success(
                applied: 1,
                new ClinicApiError { Code = "PERSON_PHOTO_NOT_FOUND", CoreId = "8", Message = "missing 8" }),
        };

        await new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
        {
            Clock = () => now,
        }.StartAsync(registration, CustomerId, CancellationToken.None);

        string persisted = File.ReadAllText(FilePhotoSyncStateStore.PhotoSyncStatePath(registration));
        Assert.Contains("\"person_id\": \"8\"", persisted, StringComparison.Ordinal);
        Assert.Contains("\"last_attempt_at\"", persisted, StringComparison.Ordinal);
        Assert.Contains("\"next_retry_at\"", persisted, StringComparison.Ordinal);
        Assert.Equal(PhotoSyncStatus.Incomplete, store.Read(registration).Status);

        var restarted = new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
        {
            Clock = () => now,
        };
        await restarted.StartAsync(registration, CustomerId, CancellationToken.None);
        Assert.Equal(0, reader.ReadByIdCalls);

        now = now.AddMinutes(30);
        api.Result = Success(applied: 1);
        await restarted.StartAsync(registration, CustomerId, CancellationToken.None);

        var restored = store.Read(registration);
        Assert.Equal(PhotoSyncStatus.Completed, restored.Status);
        Assert.Empty(restored.UnresolvedPhotos);
        Assert.Equal("9", restored.LastPersonId);
    }

    [Fact]
    public async Task Older_state_without_retry_timestamps_is_eligible_once_and_then_waits()
    {
        var now = new DateTimeOffset(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
        string directory = Path.Combine(Path.GetTempPath(), "photo-sync-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var registration = RegistrationIn(directory);
        string path = FilePhotoSyncStateStore.PhotoSyncStatePath(registration);
        await File.WriteAllTextAsync(path, """
            {
              "status": "incomplete",
              "last_person_id": "9",
              "unresolved_person_ids": [ "8" ],
              "unresolved_photos": [
                { "person_id": "8", "reason": "PERSON_PHOTO_NOT_FOUND: missing 8" }
              ]
            }
            """);

        var store = new FilePhotoSyncStateStore();
        var reader = new ScriptedPhotoReader([8]);
        var api = new PhotoClinicApi
        {
            Result = Success(
                applied: 0,
                new ClinicApiError { Code = "PERSON_PHOTO_NOT_FOUND", CoreId = "8", Message = "missing 8" }),
        };
        var orchestrator = new PersonPhotoSyncOrchestrator(reader, store, api, NullLogger<PersonPhotoSyncOrchestrator>.Instance)
        {
            Clock = () => now,
        };

        await orchestrator.StartAsync(registration, CustomerId, CancellationToken.None);

        var afterLegacyRetry = store.Read(registration);
        var unresolved = Assert.Single(afterLegacyRetry.UnresolvedPhotos);
        Assert.Equal(now, unresolved.LastAttemptAt);
        Assert.Equal(now.AddMinutes(30), unresolved.NextRetryAt);
        Assert.Equal(PhotoSyncStatus.Incomplete, afterLegacyRetry.Status);
        Assert.Equal(1, reader.ReadByIdCalls);

        await orchestrator.StartAsync(registration, CustomerId, CancellationToken.None);
        Assert.Equal(1, reader.ReadByIdCalls);
    }

    private static TenantRegistration RegistrationIn(string directory) =>
        new(
            CustomerId.ToString("D"),
            "branch",
            true,
            directory,
            "sql",
            "db",
            "login",
            "https://clinic.example");

    private static ClinicHttpResult<PersonPhotoSyncResponse> Success(int applied, params ClinicApiError[] errors) =>
        new(
            true,
            200,
            new PersonPhotoSyncResponse
            {
                AppliedCount = applied,
                Errors = errors,
            },
            null);

    [Fact]
    public async Task Start_retries_the_same_batch_after_a_failed_attempt()
    {
        var store = new MemoryPhotoStateStore();
        var reader = new ScriptedPhotoReader([4]);
        var api = new PhotoClinicApi
        {
            Result = new ClinicHttpResult<PersonPhotoSyncResponse>(false, 503, null, "busy"),
        };
        var orchestrator = new PersonPhotoSyncOrchestrator(
            reader,
            store,
            api,
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);

        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Null(store.State.LastPersonId);
        Assert.Empty(store.State.UnresolvedPhotos);
        Assert.Equal(PhotoSyncStatus.Failed, store.State.Status);

        api.Result = new ClinicHttpResult<PersonPhotoSyncResponse>(
            true,
            200,
            new PersonPhotoSyncResponse { AppliedCount = 1 },
            null);
        await orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);

        Assert.Equal(2, api.Calls);
        Assert.Contains(null, reader.AfterKeys);
        Assert.Equal(PhotoSyncStatus.Completed, store.State.Status);
        Assert.Equal("4", store.State.LastPersonId);
    }

    [Fact]
    public async Task Two_clinics_enter_photo_sync_together()
    {
        var entered = 0;
        var bothEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reader = new BlockingPhotoReader(async () =>
        {
            if (Interlocked.Increment(ref entered) >= 2)
                bothEntered.TrySetResult();
            await release.Task;
        });
        var orchestrator = new PersonPhotoSyncOrchestrator(
            reader,
            new MemoryPhotoStateStore(),
            new PhotoClinicApi(),
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);
        var otherCustomer = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var first = orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);
        var second = orchestrator.StartAsync(Registration, otherCustomer, CancellationToken.None);
        var finished = await Task.WhenAny(bothEntered.Task, Task.Delay(TimeSpan.FromSeconds(3)));
        release.TrySetResult();
        await Task.WhenAll(first, second);

        Assert.Same(bothEntered.Task, finished);
        Assert.Equal(2, entered);
    }

    [Fact]
    public async Task The_same_clinic_does_not_start_a_second_photo_loop()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0;
        var reader = new BlockingPhotoReader(async () =>
        {
            Interlocked.Increment(ref reads);
            entered.TrySetResult();
            await release.Task;
        });
        var orchestrator = new PersonPhotoSyncOrchestrator(
            reader,
            new MemoryPhotoStateStore(),
            new PhotoClinicApi(),
            NullLogger<PersonPhotoSyncOrchestrator>.Instance);

        var first = orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);
        await entered.Task;
        var second = orchestrator.StartAsync(Registration, CustomerId, CancellationToken.None);
        release.TrySetResult();
        await first;

        Assert.True(second.IsCompletedSuccessfully);
        Assert.Equal(1, reads);
    }

    private sealed class BlockingPhotoReader(Func<Task> onRead) : IPersonPhotoReader
    {
        public async Task<IReadOnlyList<PersonPhotoCandidate>> ReadPageAsync(
            string? afterPersonId,
            int limit,
            CancellationToken cancellationToken)
        {
            await onRead();
            return [];
        }

        public Task<IReadOnlyList<PersonPhotoCandidate>> ReadByIdsAsync(
            IReadOnlyList<string> personIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PersonPhotoCandidate>>([]);
    }

    private sealed class MemoryPhotoStateStore : IPhotoSyncStateStore
    {
        public PhotoSyncState State { get; set; } = new();

        public PhotoSyncState Read(TenantRegistration registration) => State;

        public void Write(TenantRegistration registration, PhotoSyncState state) => State = state;
    }

    private sealed class ScriptedPhotoReader(params int[] personIds) : IPersonPhotoReader
    {
        public List<string?> AfterKeys { get; } = [];

        public int ReadByIdCalls { get; private set; }

        public Task<IReadOnlyList<PersonPhotoCandidate>> ReadPageAsync(
            string? afterPersonId,
            int limit,
            CancellationToken cancellationToken)
        {
            AfterKeys.Add(afterPersonId);
            int after = int.TryParse(afterPersonId, out int parsed) ? parsed : 0;
            IReadOnlyList<PersonPhotoCandidate> page = personIds
                .Where(id => id > after)
                .Take(limit)
                .Select(id => new PersonPhotoCandidate(id.ToString(), [9]))
                .ToArray();
            return Task.FromResult(page);
        }

        public Task<IReadOnlyList<PersonPhotoCandidate>> ReadByIdsAsync(
            IReadOnlyList<string> requestedIds,
            CancellationToken cancellationToken)
        {
            ReadByIdCalls++;
            var wanted = requestedIds.ToHashSet(StringComparer.Ordinal);
            IReadOnlyList<PersonPhotoCandidate> page = personIds
                .Where(id => wanted.Contains(id.ToString()))
                .Select(id => new PersonPhotoCandidate(id.ToString(), [9]))
                .ToArray();
            return Task.FromResult(page);
        }
    }

    private sealed class ListLogger : ILogger<PersonPhotoSyncOrchestrator>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }

    private sealed class PhotoClinicApi : IClinicApiClient
    {
        public ClinicHttpResult<PersonPhotoSyncResponse> Result { get; set; } =
            new(true, 200, new PersonPhotoSyncResponse { AppliedCount = 1 }, null);

        public int Calls { get; private set; }

        public List<PersonPhotoSyncRequest> Requests { get; } = [];

        public Task<ClinicHttpResult<PersonPhotoSyncResponse>> SyncPersonPhotosAsync(
            PersonPhotoSyncRequest request,
            CancellationToken cancellationToken)
        {
            Calls++;
            Requests.Add(request);
            return Task.FromResult(Result);
        }

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(CoreFirstSyncRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken,
            string? apiKey = null) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
