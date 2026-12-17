using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Sync;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;

public sealed class CoreFirstSyncOrchestrator(
    IClinicApiClient clinicApi,
    IEnumerable<ICoreFirstSyncTableHandler> handlers,
    ICoreFirstSyncStateStore stateStore,
    ILogger<CoreFirstSyncOrchestrator> logger) : ICoreFirstSyncOrchestrator
{
    /// <summary>
    /// Time spent posting history before the cycle continues with pull and push.
    /// A slow page still finishes; the next page waits for the following cycle.
    /// </summary>
    public static readonly TimeSpan Budget = TimeSpan.FromMinutes(1);

    public Func<DateTimeOffset> Clock { get; set; } = static () => DateTimeOffset.UtcNow;

    private readonly Dictionary<string, ICoreFirstSyncTableHandler> handlersByTable =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);

    public async Task<CoreFirstSyncResult> HandleAsync(
        TenantRegistration registration,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);

        var state = stateStore.Read(registration);
        if (state.Blocked)
        {
            return new CoreFirstSyncResult(
                false,
                false,
                0,
                null,
                state.LastError ?? "FIRST_SYNC_STATE_UNREADABLE");
        }

        if (state.Status == CoreFirstSyncStatus.Completed)
        {
            return new CoreFirstSyncResult(true, false, 0, null, null);
        }

        state.Status = CoreFirstSyncStatus.InProgress;
        state.LastError = null;
        stateStore.Write(registration, state);

        var postedCount = 0;
        CoreFirstSyncResponse? lastResponse = null;
        var deadline = Clock() + Budget;
        var (tableIndex, afterKey) = ResumePosition(state);
        int clinicalStart = Array.FindIndex(
            SyncTableNames.CoreFirstSync,
            name => string.Equals(name, SyncTableNames.Persons, StringComparison.OrdinalIgnoreCase));

        // A checkpoint on persons or later must not skip service statuses. Services in the
        // clinical batch reference those rows, and an earlier empty pass is not retried otherwise.
        if (clinicalStart > 0 && tableIndex >= clinicalStart && !state.LookupsAcknowledged)
        {
            string? clinicalTable = state.LastTable;
            string? clinicalKey = state.LastKey;
            var reference = await DrainAsync(
                registration,
                state,
                customerId,
                0,
                clinicalStart,
                null,
                postedCount,
                lastResponse,
                deadline,
                cancellationToken);
            if (reference.Failure is not null)
            {
                state.LastTable = clinicalTable;
                state.LastKey = clinicalKey;
                state.Status = CoreFirstSyncStatus.Failed;
                state.LastError = reference.Failure.ErrorMessage;
                stateStore.Write(registration, state);
                return reference.Failure;
            }

            if (reference.Paused)
            {
                return Paused(customerId, reference.PostedCount, reference.Response);
            }

            postedCount = reference.PostedCount;
            lastResponse = reference.Response;
            state.LastTable = clinicalTable;
            state.LastKey = clinicalKey;
            state.LookupsAcknowledged = true;
            state.Status = CoreFirstSyncStatus.InProgress;
            state.LastError = null;
            stateStore.Write(registration, state);
        }

        var drained = await DrainAsync(
            registration,
            state,
            customerId,
            tableIndex,
            SyncTableNames.CoreFirstSync.Length,
            afterKey,
            postedCount,
            lastResponse,
            deadline,
            cancellationToken);
        if (drained.Failure is not null)
            return drained.Failure;

        if (drained.Paused)
            return Paused(customerId, drained.PostedCount, drained.Response);

        postedCount = drained.PostedCount;
        lastResponse = drained.Response;

        state.Status = CoreFirstSyncStatus.Completed;
        state.LastError = null;
        state.LastTable = null;
        state.LastKey = null;
        state.LastOffset = null;
        stateStore.Write(registration, state);

        logger.LogInformation(
            "Core first sync completed for customer {CustomerId} with {PostedCount} row(s) posted.",
            customerId,
            postedCount);

        return new CoreFirstSyncResult(true, postedCount > 0, postedCount, lastResponse, null);
    }

    private CoreFirstSyncResult Paused(Guid customerId, int postedCount, CoreFirstSyncResponse? lastResponse)
    {
        logger.LogInformation(
            "Core first sync paused for customer {CustomerId} after {PostedCount} row(s) so incremental sync can run.",
            customerId,
            postedCount);

        return new CoreFirstSyncResult(true, postedCount > 0, postedCount, lastResponse, null);
    }

    private async Task<DrainOutcome> DrainAsync(
        TenantRegistration registration,
        CoreFirstSyncState state,
        Guid customerId,
        int tableIndex,
        int endIndex,
        string? afterKey,
        int postedCount,
        CoreFirstSyncResponse? lastResponse,
        DateTimeOffset deadline,
        CancellationToken cancellationToken)
    {
        var batch = new CoreFirstSyncRequestBatch();
        string? batchTable = null;
        string? batchKey = null;
        string? nextTable;
        string? nextKey;

        for (; tableIndex < endIndex;)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Clock() >= deadline)
            {
                if (batch.HasRows)
                {
                    (nextTable, nextKey) = Continuation(tableIndex, afterKey);
                    var pausedPost = await PostAsync(
                        registration,
                        state,
                        customerId,
                        batch,
                        batchTable!,
                        batchKey,
                        nextTable,
                        nextKey,
                        postedCount,
                        lastResponse,
                        cancellationToken);
                    if (pausedPost.Failure is not null)
                        return new DrainOutcome(pausedPost.Failure, postedCount, lastResponse, false);

                    postedCount = pausedPost.PostedCount;
                    lastResponse = pausedPost.Response;
                }

                return new DrainOutcome(null, postedCount, lastResponse, true);
            }

            var tableName = SyncTableNames.CoreFirstSync[tableIndex];
            if (!handlersByTable.TryGetValue(tableName, out var handler))
            {
                logger.LogWarning(
                    "No first-sync handler registered for table {TableName}; skipping.",
                    tableName);

                if (batch.HasRows)
                {
                    (nextTable, nextKey) = Continuation(tableIndex, afterKey);
                    var flushed = await PostAsync(
                        registration,
                        state,
                        customerId,
                        batch,
                        batchTable!,
                        batchKey,
                        nextTable,
                        nextKey,
                        postedCount,
                        lastResponse,
                        cancellationToken);
                    if (flushed.Failure is not null)
                        return new DrainOutcome(flushed.Failure, postedCount, lastResponse, false);

                    postedCount = flushed.PostedCount;
                    lastResponse = flushed.Response;
                    batch = new CoreFirstSyncRequestBatch();
                    batchTable = null;
                }

                tableIndex++;
                afterKey = null;
                continue;
            }

            int room = SyncTableNames.CoreFirstSyncRowBudget - batch.RowCount;
            if (room <= 0)
            {
                (nextTable, nextKey) = Continuation(tableIndex, afterKey);
                var flushed = await PostAsync(
                    registration,
                    state,
                    customerId,
                    batch,
                    batchTable!,
                    batchKey,
                    nextTable,
                    nextKey,
                    postedCount,
                    lastResponse,
                    cancellationToken);
                if (flushed.Failure is not null)
                    return new DrainOutcome(flushed.Failure, postedCount, lastResponse, false);

                postedCount = flushed.PostedCount;
                lastResponse = flushed.Response;
                batch = new CoreFirstSyncRequestBatch();
                batchTable = null;
                continue;
            }

            int limit = Math.Min(room, SyncTableNames.CoreFirstSyncLimit);
            IReadOnlyList<JsonElement> page;
            try
            {
                page = await handler.ReadPageAsync(afterKey, limit, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return new DrainOutcome(
                    await FailAfterAcknowledgingBatchAsync(
                    registration,
                    state,
                    customerId,
                    batch,
                    batchTable,
                    batchKey,
                    tableName,
                    afterKey,
                    postedCount,
                    lastResponse,
                    $"First sync read failed for table {tableName}: {exception.Message}",
                    cancellationToken),
                    postedCount,
                    lastResponse,
                    false);
            }

            if (page.Count == 0)
            {
                tableIndex++;
                afterKey = null;
                continue;
            }

            if (!batch.HasRows)
            {
                batchTable = tableName;
                batchKey = afterKey;
            }

            var taken = 0;
            try
            {
                foreach (JsonElement row in page)
                {
                    if (!batch.TryAdd(tableName, row))
                        break;

                    afterKey = RowKey(row);
                    taken++;
                }
            }
            catch (InvalidOperationException exception)
            {
                return new DrainOutcome(
                    await FailAfterAcknowledgingBatchAsync(
                    registration,
                    state,
                    customerId,
                    batch,
                    batchTable,
                    batchKey,
                    tableName,
                    afterKey,
                    postedCount,
                    lastResponse,
                    exception.Message,
                    cancellationToken),
                    postedCount,
                    lastResponse,
                    false);
            }

            if (taken == 0)
            {
                (nextTable, nextKey) = Continuation(tableIndex, afterKey);
                var flushed = await PostAsync(
                    registration,
                    state,
                    customerId,
                    batch,
                    batchTable!,
                    batchKey,
                    nextTable,
                    nextKey,
                    postedCount,
                    lastResponse,
                    cancellationToken);
                if (flushed.Failure is not null)
                    return new DrainOutcome(flushed.Failure, postedCount, lastResponse, false);

                postedCount = flushed.PostedCount;
                lastResponse = flushed.Response;
                batch = new CoreFirstSyncRequestBatch();
                batchTable = null;
                continue;
            }

            bool tableExhausted = taken == page.Count && page.Count < limit;
            bool budgetFull = batch.RowCount >= SyncTableNames.CoreFirstSyncRowBudget || taken < page.Count;
            if (tableExhausted)
            {
                tableIndex++;
                afterKey = null;
            }

            if (!budgetFull && tableIndex < endIndex)
                continue;

            (nextTable, nextKey) = Continuation(tableIndex, afterKey);
            var posted = await PostAsync(
                registration,
                state,
                customerId,
                batch,
                batchTable!,
                batchKey,
                nextTable,
                nextKey,
                postedCount,
                lastResponse,
                cancellationToken);
            if (posted.Failure is not null)
                return new DrainOutcome(posted.Failure, postedCount, lastResponse, false);

            postedCount = posted.PostedCount;
            lastResponse = posted.Response;
            batch = new CoreFirstSyncRequestBatch();
            batchTable = null;
        }

        if (batch.HasRows)
        {
            (nextTable, nextKey) = Continuation(tableIndex, afterKey);
            var posted = await PostAsync(
                registration,
                state,
                customerId,
                batch,
                batchTable!,
                batchKey,
                nextTable,
                nextKey,
                postedCount,
                lastResponse,
                cancellationToken);
            if (posted.Failure is not null)
                return new DrainOutcome(posted.Failure, postedCount, lastResponse, false);

            postedCount = posted.PostedCount;
            lastResponse = posted.Response;
        }

        return new DrainOutcome(null, postedCount, lastResponse, false);
    }

    private async Task<(CoreFirstSyncResult? Failure, int PostedCount, CoreFirstSyncResponse? Response)> PostAsync(
        TenantRegistration registration,
        CoreFirstSyncState state,
        Guid customerId,
        CoreFirstSyncRequestBatch batch,
        string tableName,
        string? afterKey,
        string? nextTable,
        string? nextKey,
        int postedCount,
        CoreFirstSyncResponse? lastResponse,
        CancellationToken cancellationToken)
    {
        bool sameCheckpoint = string.Equals(state.LastTable, tableName, StringComparison.OrdinalIgnoreCase)
            && string.Equals(state.LastKey ?? "", afterKey ?? "", StringComparison.Ordinal);
        var batchId = sameCheckpoint && Guid.TryParse(state.PendingBatchId, out _)
            ? state.PendingBatchId!
            : Guid.NewGuid().ToString("D");
        var request = new CoreFirstSyncRequest
        {
            CustomerId = customerId.ToString("D"),
            BatchId = batchId,
            Changes = batch.CopyChanges(),
        };

        ClinicHttpResult<CoreFirstSyncResponse> response;
        try
        {
            response = await clinicApi.FirstSyncAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            state.PendingBatchId = IsUncertain(exception) ? batchId : null;
            return (
                Fail(
                    registration,
                    state,
                    tableName,
                    afterKey,
                    postedCount,
                    lastResponse,
                    IsUncertain(exception)
                        ? "FIRST_SYNC_TIMEOUT"
                        : $"First sync API call failed for table {tableName}: {exception.Message}"),
                postedCount,
                lastResponse);
        }

        lastResponse = response.Data;
        if (!response.Succeeded || response.Data is null)
        {
            bool uncertain = response.StatusCode == 0 || IsUncertainMessage(response.ErrorMessage);
            state.PendingBatchId = uncertain ? batchId : null;
            return (
                Fail(
                    registration,
                    state,
                    tableName,
                    afterKey,
                    postedCount,
                    lastResponse,
                    uncertain
                        ? "FIRST_SYNC_TIMEOUT"
                        : response.ErrorMessage ?? $"Clinic API first-sync failed for table {tableName}."),
                postedCount,
                lastResponse);
        }

        if (response.Data.Errors is { Count: > 0 })
        {
            return (
                Fail(
                    registration,
                    state,
                    tableName,
                    afterKey,
                    postedCount,
                    lastResponse,
                    response.Data.Errors[0].Message ?? "Clinic first-sync returned row errors."),
                postedCount,
                lastResponse);
        }

        postedCount += batch.RowCount;
        state.LastTable = nextTable;
        state.LastKey = nextKey;
        state.LastOffset = null;
        state.PendingBatchId = null;
        if (NextTableIsClinical(nextTable))
            state.LookupsAcknowledged = true;
        stateStore.Write(registration, state);
        return (null, postedCount, lastResponse);
    }

    private static (int TableIndex, string? AfterKey) ResumePosition(CoreFirstSyncState state)
    {
        if (string.IsNullOrWhiteSpace(state.LastTable))
            return (0, null);

        int index = Array.FindIndex(
            SyncTableNames.CoreFirstSync,
            name => string.Equals(name, state.LastTable, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return (0, null);

        return (index, string.IsNullOrWhiteSpace(state.LastKey) ? null : state.LastKey);
    }

    private static bool NextTableIsClinical(string? nextTable)
    {
        if (string.IsNullOrWhiteSpace(nextTable))
            return true;

        int clinicalStart = Array.FindIndex(
            SyncTableNames.CoreFirstSync,
            name => string.Equals(name, SyncTableNames.Persons, StringComparison.OrdinalIgnoreCase));
        int nextIndex = Array.FindIndex(
            SyncTableNames.CoreFirstSync,
            name => string.Equals(name, nextTable, StringComparison.OrdinalIgnoreCase));
        return clinicalStart >= 0 && (nextIndex < 0 || nextIndex >= clinicalStart);
    }

    private static bool IsUncertain(Exception exception) =>
        exception is HttpRequestException or TaskCanceledException || IsUncertainMessage(exception.Message);

    private static bool IsUncertainMessage(string? message) =>
        !string.IsNullOrWhiteSpace(message)
        && (message.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || message.Contains("timed out", StringComparison.OrdinalIgnoreCase));

    private static (string? Table, string? AfterKey) Continuation(int tableIndex, string? afterKey)
    {
        if ((uint)tableIndex >= (uint)SyncTableNames.CoreFirstSync.Length)
            return (null, null);

        return (SyncTableNames.CoreFirstSync[tableIndex], afterKey);
    }

    private static string RowKey(JsonElement row)
    {
        if (row.ValueKind == JsonValueKind.Object
            && row.TryGetProperty("core_id", out JsonElement coreId))
        {
            string? key = coreId.ValueKind switch
            {
                JsonValueKind.String => coreId.GetString(),
                JsonValueKind.Number => coreId.GetRawText(),
                _ => null,
            };
            if (!string.IsNullOrWhiteSpace(key))
                return key;
        }

        throw new InvalidOperationException("First-sync row is missing core_id.");
    }

    /// <summary>
    /// A read failure must not drop rows already packed for an earlier table.
    /// Those rows are posted first. The checkpoint then stops at the table that failed.
    /// </summary>
    private async Task<CoreFirstSyncResult> FailAfterAcknowledgingBatchAsync(
        TenantRegistration registration,
        CoreFirstSyncState state,
        Guid customerId,
        CoreFirstSyncRequestBatch batch,
        string? batchTable,
        string? batchKey,
        string failedTable,
        string? failedKey,
        int postedCount,
        CoreFirstSyncResponse? lastResponse,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        if (batch.HasRows)
        {
            var posted = await PostAsync(
                registration,
                state,
                customerId,
                batch,
                batchTable!,
                batchKey,
                failedTable,
                failedKey,
                postedCount,
                lastResponse,
                cancellationToken);
            if (posted.Failure is not null)
                return posted.Failure;

            postedCount = posted.PostedCount;
            lastResponse = posted.Response;
        }

        return Fail(
            registration,
            state,
            failedTable,
            failedKey,
            postedCount,
            lastResponse,
            errorMessage);
    }

    private CoreFirstSyncResult Fail(
        TenantRegistration registration,
        CoreFirstSyncState state,
        string tableName,
        string? afterKey,
        int postedCount,
        CoreFirstSyncResponse? lastResponse,
        string errorMessage)
    {
        logger.LogWarning(
            "Core first sync failed for table {TableName} after key {AfterKey}. {ErrorMessage}",
            tableName,
            afterKey,
            errorMessage);

        state.Status = CoreFirstSyncStatus.Failed;
        state.LastError = PersistedSyncError.FromMessage(errorMessage);
        state.LastTable = tableName;
        state.LastKey = afterKey;
        state.LastOffset = null;
        stateStore.Write(registration, state);

        return new CoreFirstSyncResult(false, postedCount > 0, postedCount, lastResponse, errorMessage);
    }

    private sealed record DrainOutcome(
        CoreFirstSyncResult? Failure,
        int PostedCount,
        CoreFirstSyncResponse? Response,
        bool Paused);
}
