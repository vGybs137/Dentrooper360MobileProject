using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.Orchestration;

public sealed class CoreFirstSyncSyncOrchestrator(
    IClinicApiClient clinicApi,
    IEnumerable<ICoreFirstSyncTableHandler> handlers,
    ICoreFirstSyncStateStore stateStore,
    ILogger<CoreFirstSyncSyncOrchestrator> logger) : ICoreFirstSyncSyncOrchestrator
{
    private readonly Dictionary<string, ICoreFirstSyncTableHandler> handlersByTable =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);

    public async Task<CoreFirstSyncSyncResult> HandleAsync(
        TenantRegistration registration,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);

        var state = stateStore.Read(registration);
        if (state.Status == CoreFirstSyncStatus.Completed)
        {
            return new CoreFirstSyncSyncResult(true, false, 0, null, null);
        }

        state.Status = CoreFirstSyncStatus.InProgress;
        state.LastError = null;
        stateStore.Write(registration, state);

        var postedCount = 0;
        CoreFirstSyncResponse? lastResponse = null;
        var batch = new CoreFirstSyncRequestBatch();
        string? batchTable = null;
        var batchOffset = 0;
        var (tableIndex, offset) = ResumePosition(state);
        string? nextTable;
        int nextOffset;

        for (; tableIndex < SyncTableNames.CoreFirstSync.Length;)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tableName = SyncTableNames.CoreFirstSync[tableIndex];
            if (!handlersByTable.TryGetValue(tableName, out var handler))
            {
                logger.LogWarning(
                    "No first-sync handler registered for table {TableName}; skipping.",
                    tableName);

                if (batch.HasRows)
                {
                    (nextTable, nextOffset) = Continuation(tableIndex, offset);
                    var flushed = await PostAsync(
                        registration,
                        state,
                        customerId,
                        batch,
                        batchTable!,
                        batchOffset,
                        nextTable,
                        nextOffset,
                        postedCount,
                        lastResponse,
                        cancellationToken);
                    if (flushed.Failure is not null)
                        return flushed.Failure;

                    postedCount = flushed.PostedCount;
                    lastResponse = flushed.Response;
                    batch = new CoreFirstSyncRequestBatch();
                    batchTable = null;
                }

                tableIndex++;
                offset = 0;
                continue;
            }

            int room = SyncTableNames.CoreFirstSyncRowBudget - batch.RowCount;
            if (room <= 0)
            {
                (nextTable, nextOffset) = Continuation(tableIndex, offset);
                var flushed = await PostAsync(
                    registration,
                    state,
                    customerId,
                    batch,
                    batchTable!,
                    batchOffset,
                    nextTable,
                    nextOffset,
                    postedCount,
                    lastResponse,
                    cancellationToken);
                if (flushed.Failure is not null)
                    return flushed.Failure;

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
                page = await handler.ReadPageAsync(offset, limit, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return Fail(
                    registration,
                    state,
                    tableName,
                    offset,
                    postedCount,
                    lastResponse,
                    $"First sync read failed for table {tableName}: {exception.Message}");
            }

            if (page.Count == 0)
            {
                tableIndex++;
                offset = 0;
                continue;
            }

            if (!batch.HasRows)
            {
                batchTable = tableName;
                batchOffset = offset;
            }

            var taken = 0;
            foreach (JsonElement row in page)
            {
                if (!batch.TryAdd(tableName, row))
                    break;

                taken++;
            }

            if (taken == 0)
            {
                (nextTable, nextOffset) = Continuation(tableIndex, offset);
                var flushed = await PostAsync(
                    registration,
                    state,
                    customerId,
                    batch,
                    batchTable!,
                    batchOffset,
                    nextTable,
                    nextOffset,
                    postedCount,
                    lastResponse,
                    cancellationToken);
                if (flushed.Failure is not null)
                    return flushed.Failure;

                postedCount = flushed.PostedCount;
                lastResponse = flushed.Response;
                batch = new CoreFirstSyncRequestBatch();
                batchTable = null;
                continue;
            }

            offset += taken;
            bool tableExhausted = taken == page.Count && page.Count < limit;
            bool budgetFull = batch.RowCount >= SyncTableNames.CoreFirstSyncRowBudget || taken < page.Count;
            if (tableExhausted)
            {
                tableIndex++;
                offset = 0;
            }

            if (!budgetFull && tableIndex < SyncTableNames.CoreFirstSync.Length)
                continue;

            (nextTable, nextOffset) = Continuation(tableIndex, offset);
            var posted = await PostAsync(
                registration,
                state,
                customerId,
                batch,
                batchTable!,
                batchOffset,
                nextTable,
                nextOffset,
                postedCount,
                lastResponse,
                cancellationToken);
            if (posted.Failure is not null)
                return posted.Failure;

            postedCount = posted.PostedCount;
            lastResponse = posted.Response;
            batch = new CoreFirstSyncRequestBatch();
            batchTable = null;
        }

        if (batch.HasRows)
        {
            (nextTable, nextOffset) = Continuation(tableIndex, offset);
            var posted = await PostAsync(
                registration,
                state,
                customerId,
                batch,
                batchTable!,
                batchOffset,
                nextTable,
                nextOffset,
                postedCount,
                lastResponse,
                cancellationToken);
            if (posted.Failure is not null)
                return posted.Failure;

            postedCount = posted.PostedCount;
            lastResponse = posted.Response;
        }

        state.Status = CoreFirstSyncStatus.Completed;
        state.LastError = null;
        state.LastTable = null;
        state.LastOffset = null;
        stateStore.Write(registration, state);

        logger.LogInformation(
            "Core first sync completed for customer {CustomerId} with {PostedCount} row(s) posted.",
            customerId,
            postedCount);

        return new CoreFirstSyncSyncResult(true, postedCount > 0, postedCount, lastResponse, null);
    }

    private async Task<(CoreFirstSyncSyncResult? Failure, int PostedCount, CoreFirstSyncResponse? Response)> PostAsync(
        TenantRegistration registration,
        CoreFirstSyncState state,
        Guid customerId,
        CoreFirstSyncRequestBatch batch,
        string tableName,
        int offset,
        string? nextTable,
        int nextOffset,
        int postedCount,
        CoreFirstSyncResponse? lastResponse,
        CancellationToken cancellationToken)
    {
        var request = new CoreFirstSyncRequest
        {
            CustomerId = customerId.ToString("D"),
            BatchId = Guid.NewGuid().ToString("D"),
            Changes = batch.CopyChanges(),
        };

        ClinicHttpResult<CoreFirstSyncResponse> response;
        try
        {
            response = await clinicApi.FirstSyncAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return (
                Fail(
                    registration,
                    state,
                    tableName,
                    offset,
                    postedCount,
                    lastResponse,
                    $"First sync API call failed for table {tableName}: {exception.Message}"),
                postedCount,
                lastResponse);
        }

        lastResponse = response.Data;
        if (!response.Succeeded || response.Data is null)
        {
            return (
                Fail(
                    registration,
                    state,
                    tableName,
                    offset,
                    postedCount,
                    lastResponse,
                    response.ErrorMessage ?? $"Clinic API first-sync failed for table {tableName}."),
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
                    offset,
                    postedCount,
                    lastResponse,
                    response.Data.Errors[0].Message ?? "Clinic first-sync returned row errors."),
                postedCount,
                lastResponse);
        }

        postedCount += batch.RowCount;
        state.LastTable = nextTable;
        state.LastOffset = nextOffset;
        stateStore.Write(registration, state);
        return (null, postedCount, lastResponse);
    }

    private static (int TableIndex, int Offset) ResumePosition(CoreFirstSyncState state)
    {
        if (string.IsNullOrWhiteSpace(state.LastTable))
            return (0, 0);

        int index = Array.FindIndex(
            SyncTableNames.CoreFirstSync,
            name => string.Equals(name, state.LastTable, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return (0, 0);

        int offset = state.LastOffset.GetValueOrDefault();
        return (index, offset < 0 ? 0 : offset);
    }

    private static (string? Table, int Offset) Continuation(int tableIndex, int offset)
    {
        if ((uint)tableIndex >= (uint)SyncTableNames.CoreFirstSync.Length)
            return (null, 0);

        return (SyncTableNames.CoreFirstSync[tableIndex], offset);
    }

    private CoreFirstSyncSyncResult Fail(
        TenantRegistration registration,
        CoreFirstSyncState state,
        string tableName,
        int offset,
        int postedCount,
        CoreFirstSyncResponse? lastResponse,
        string errorMessage)
    {
        logger.LogWarning(
            "Core first sync failed for table {TableName} at offset {Offset}. {ErrorMessage}",
            tableName,
            offset,
            errorMessage);

        state.Status = CoreFirstSyncStatus.Failed;
        state.LastError = errorMessage;
        state.LastTable = tableName;
        state.LastOffset = offset;
        stateStore.Write(registration, state);

        return new CoreFirstSyncSyncResult(false, postedCount > 0, postedCount, lastResponse, errorMessage);
    }
}
