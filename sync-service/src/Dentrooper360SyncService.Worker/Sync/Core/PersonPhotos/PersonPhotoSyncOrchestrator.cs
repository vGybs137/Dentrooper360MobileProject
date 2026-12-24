using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

/// <summary>
/// Sends historical photos after clinical sync. One loop runs at a time per clinic and does not hold the sync lock.
/// A failed post leaves the checkpoint on the last acknowledged person.
/// </summary>
public sealed class PersonPhotoSyncOrchestrator(
    IPersonPhotoReader reader,
    IPhotoSyncStateStore stateStore,
    IClinicApiClient clinicApi,
    ILogger<PersonPhotoSyncOrchestrator> logger) : IPersonPhotoSyncOrchestrator
{
    public static readonly TimeSpan Budget = TimeSpan.FromSeconds(20);

    public static readonly TimeSpan UnresolvedRetryCooldown = TimeSpan.FromMinutes(30);

    public Func<DateTimeOffset> Clock { get; set; } = static () => DateTimeOffset.UtcNow;

    private static readonly HashSet<string> PermanentErrorCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PERSON_PHOTO_NOT_FOUND",
        "PERSON_PHOTO_INVALID",
    };

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _gates = new(StringComparer.OrdinalIgnoreCase);

    public Task StartAsync(TenantRegistration registration, Guid customerId, CancellationToken cancellationToken)
    {
        var gate = _gates.GetOrAdd(customerId.ToString("D"), static _ => new SemaphoreSlim(1, 1));
        if (!gate.Wait(0))
            return Task.CompletedTask;

        return Task.Run(() => RunAsync(registration, customerId, gate, cancellationToken), CancellationToken.None);
    }

    private async Task RunAsync(
        TenantRegistration registration,
        Guid customerId,
        SemaphoreSlim gate,
        CancellationToken cancellationToken)
    {
        try
        {
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(Budget);
            var token = budget.Token;
            var deadline = DateTimeOffset.UtcNow + Budget;

            var initial = stateStore.Read(registration);
            initial.RestoreLegacyUnresolved();
            if (initial.Status == PhotoSyncStatus.Completed && initial.UnresolvedPhotos.Count == 0)
                return;

            var retry = await RetryUnresolvedAsync(registration, customerId, initial, deadline, token);
            if (retry == UnresolvedRetryOutcome.Stopped)
                return;

            initial = stateStore.Read(registration);
            if (initial.Status is PhotoSyncStatus.Completed or PhotoSyncStatus.Incomplete)
            {
                if (retry == UnresolvedRetryOutcome.Continued)
                    FinishScan(registration, initial);
                return;
            }

            while (DateTimeOffset.UtcNow < deadline && !token.IsCancellationRequested)
            {
                if (deadline - DateTimeOffset.UtcNow < TimeSpan.FromSeconds(SqlPersonPhotoReader.CommandTimeoutSeconds))
                {
                    var checkpoint = stateStore.Read(registration);
                    checkpoint.RestoreLegacyUnresolved();
                    stateStore.Write(registration, checkpoint);
                    return;
                }

                var state = stateStore.Read(registration);
                state.RestoreLegacyUnresolved();

                IReadOnlyList<PersonPhotoCandidate> page;
                try
                {
                    page = await reader.ReadPageAsync(state.LastPersonId, PersonPhotoBatchPlanner.MaxPhotosPerRead, token);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    state.Status = PhotoSyncStatus.Failed;
                    state.LastError = PersistedSyncError.FromException(exception);
                    stateStore.Write(registration, state);
                    logger.LogWarning(exception, "Historical photo read failed for customer {CustomerId}.", customerId);
                    return;
                }

                if (page.Count == 0)
                {
                    FinishScan(registration, state);
                    return;
                }

                var plan = PersonPhotoBatchPlanner.Plan(page);
                if (plan.ToSend.Count > 0)
                {
                    if (deadline - DateTimeOffset.UtcNow < TimeSpan.FromSeconds(5))
                    {
                        return;
                    }

                    var response = await clinicApi.SyncPersonPhotosAsync(
                        new PersonPhotoSyncRequest
                        {
                            CustomerId = customerId.ToString("D"),
                            BatchId = Guid.NewGuid().ToString("D"),
                            Photos = plan.ToSend
                                .Select(photo => new PersonPhotoSyncItem
                                {
                                    CoreId = photo.PersonId,
                                    ProfilePhoto = photo.Base64Photo,
                                })
                                .ToList(),
                        },
                        token);

                    if (!response.Succeeded)
                    {
                        var detail = response.ErrorMessage ?? "Photo batch was not acknowledged.";
                        state.Status = PhotoSyncStatus.Failed;
                        state.LastError = PersistedSyncError.FromMessage(detail);
                        stateStore.Write(registration, state);
                        logger.LogWarning(
                            "Historical photo batch was not acknowledged for customer {CustomerId}. {ErrorMessage}",
                            customerId,
                            detail);
                        return;
                    }

                    var permanent = RecordPermanentErrors(
                        registration,
                        customerId,
                        state,
                        plan.ToSend,
                        response.Data?.Errors);
                    if (!permanent.CanContinue)
                    {
                        state.Status = PhotoSyncStatus.Failed;
                        state.LastError = response.Data?.Errors?.FirstOrDefault()?.Message
                            ?? "Photo batch contained an error that could not be recorded.";
                        stateStore.Write(registration, state);
                        return;
                    }
                }

                if (plan.AdvanceToPersonId is null)
                    return;

                state.LastPersonId = plan.AdvanceToPersonId;
                foreach (string personId in plan.UnresolvedPersonIds)
                {
                    RecordUnresolved(state, personId, "Photo exceeds the 4 MB encoded batch limit.");
                }

                state.Status = PhotoSyncStatus.InProgress;
                state.LastError = null;
                stateStore.Write(registration, state);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Historical photo sync stopped for customer {CustomerId}.", customerId);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<UnresolvedRetryOutcome> RetryUnresolvedAsync(
        TenantRegistration registration,
        Guid customerId,
        PhotoSyncState state,
        DateTimeOffset deadline,
        CancellationToken cancellationToken)
    {
        state.RestoreLegacyUnresolved();
        DateTimeOffset now = Clock();
        var due = state.UnresolvedPhotos.Where(photo => photo.IsRetryDue(now)).ToList();
        if (due.Count == 0)
            return UnresolvedRetryOutcome.NoneDue;

        IReadOnlyList<PersonPhotoCandidate> photos;
        try
        {
            photos = await reader.ReadByIdsAsync(
                due.Select(photo => photo.PersonId).ToArray(),
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return UnresolvedRetryOutcome.Stopped;
        }
        catch (Exception exception)
        {
            state.Status = PhotoSyncStatus.Failed;
            state.LastError = PersistedSyncError.FromException(exception);
            stateStore.Write(registration, state);
            logger.LogWarning(exception, "Historical photo retry failed for customer {CustomerId}.", customerId);
            return UnresolvedRetryOutcome.Stopped;
        }

        var returned = photos.Select(photo => photo.PersonId).ToHashSet(StringComparer.Ordinal);
        foreach (var pending in due.Where(photo => !returned.Contains(photo.PersonId)))
            RecordUnresolved(state, pending.PersonId, pending.Reason);

        if (photos.Count == 0)
        {
            stateStore.Write(registration, state);
            return UnresolvedRetryOutcome.Continued;
        }

        var plan = PersonPhotoBatchPlanner.Plan(photos);
        foreach (string personId in plan.UnresolvedPersonIds)
            RecordUnresolved(state, personId, "Photo exceeds the 4 MB encoded batch limit.");

        if (plan.ToSend.Count == 0)
        {
            stateStore.Write(registration, state);
            return UnresolvedRetryOutcome.Continued;
        }

        if (deadline - DateTimeOffset.UtcNow < TimeSpan.FromSeconds(5))
        {
            return UnresolvedRetryOutcome.Stopped;
        }

        ClinicHttpResult<PersonPhotoSyncResponse> response;
        try
        {
            response = await PostPhotosAsync(customerId, plan.ToSend, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return UnresolvedRetryOutcome.Stopped;
        }
        catch (Exception exception)
        {
            state.Status = PhotoSyncStatus.Failed;
            state.LastError = PersistedSyncError.FromException(exception);
            stateStore.Write(registration, state);
            logger.LogWarning(exception, "Historical photo retry failed for customer {CustomerId}.", customerId);
            return UnresolvedRetryOutcome.Stopped;
        }

        if (!response.Succeeded)
        {
            var detail = response.ErrorMessage ?? "Photo batch was not acknowledged.";
            state.Status = PhotoSyncStatus.Failed;
            state.LastError = PersistedSyncError.FromMessage(detail);
            stateStore.Write(registration, state);
            logger.LogWarning(
                "Historical photo retry was not acknowledged for customer {CustomerId}. {ErrorMessage}",
                customerId,
                detail);
            return UnresolvedRetryOutcome.Stopped;
        }

        var permanent = RecordPermanentErrors(
            registration,
            customerId,
            state,
            plan.ToSend,
            response.Data?.Errors);
        if (!permanent.CanContinue)
        {
            state.Status = PhotoSyncStatus.Failed;
            state.LastError = response.Data?.Errors?.FirstOrDefault()?.Message
                ?? "Photo batch contained an error that could not be recorded.";
            stateStore.Write(registration, state);
            return UnresolvedRetryOutcome.Stopped;
        }

        var failed = permanent.PersonIds.ToHashSet(StringComparer.Ordinal);
        foreach (var sent in plan.ToSend)
        {
            if (!failed.Contains(sent.PersonId))
                state.Resolve(sent.PersonId);
        }

        stateStore.Write(registration, state);
        return UnresolvedRetryOutcome.Continued;
    }

    private void RecordUnresolved(PhotoSyncState state, string personId, string reason) =>
        state.RecordUnresolved(personId, reason, Clock(), UnresolvedRetryCooldown);

    private void FinishScan(TenantRegistration registration, PhotoSyncState state)
    {
        state.RestoreLegacyUnresolved();
        state.Status = state.UnresolvedPhotos.Count == 0
            ? PhotoSyncStatus.Completed
            : PhotoSyncStatus.Incomplete;
        state.LastError = state.Status == PhotoSyncStatus.Incomplete
            ? "One or more photos could not be stored."
            : null;
        stateStore.Write(registration, state);
    }

    private PermanentErrorRecord RecordPermanentErrors(
        TenantRegistration registration,
        Guid customerId,
        PhotoSyncState state,
        IReadOnlyList<PersonPhotoUpload> sent,
        IReadOnlyList<ClinicApiError>? errors)
    {
        var sentIds = sent.Select(photo => photo.PersonId).ToHashSet(StringComparer.Ordinal);
        var recorded = new List<string>();
        foreach (ClinicApiError error in errors ?? [])
        {
            string? personId = PersonIdFromError(error);
            if (string.IsNullOrWhiteSpace(personId)
                || !sentIds.Contains(personId)
                || string.IsNullOrWhiteSpace(error.Code)
                || !PermanentErrorCodes.Contains(error.Code))
            {
                return new PermanentErrorRecord(false, []);
            }

            recorded.Add(personId);
            logger.LogWarning(
                "Historical photo was not stored for customer {CustomerId} tenant {TenantCode} person {PersonId}. {ErrorCode}: {ErrorMessage}",
                customerId,
                registration.TenantCode,
                personId,
                error.Code,
                error.Message);
            RecordUnresolved(state, personId, $"{error.Code}: {error.Message}");
        }

        return new PermanentErrorRecord(true, recorded);
    }

    private static string? PersonIdFromError(ClinicApiError error)
    {
        if (!string.IsNullOrWhiteSpace(error.CoreId))
            return error.CoreId;

        if (string.IsNullOrWhiteSpace(error.Message))
            return null;

        const string marker = "core_id '";
        int start = error.Message.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return null;

        start += marker.Length;
        int end = error.Message.IndexOf('\'', start);
        return end > start ? error.Message[start..end] : null;
    }

    private Task<ClinicHttpResult<PersonPhotoSyncResponse>> PostPhotosAsync(
        Guid customerId,
        IReadOnlyList<PersonPhotoUpload> photos,
        CancellationToken cancellationToken) =>
        clinicApi.SyncPersonPhotosAsync(
            new PersonPhotoSyncRequest
            {
                CustomerId = customerId.ToString("D"),
                BatchId = Guid.NewGuid().ToString("D"),
                Photos = photos
                    .Select(photo => new PersonPhotoSyncItem
                    {
                        CoreId = photo.PersonId,
                        ProfilePhoto = photo.Base64Photo,
                    })
                    .ToList(),
            },
            cancellationToken);

    private sealed record PermanentErrorRecord(bool CanContinue, IReadOnlyList<string> PersonIds);

    private enum UnresolvedRetryOutcome
    {
        NoneDue,
        Continued,
        Stopped,
    }
}
