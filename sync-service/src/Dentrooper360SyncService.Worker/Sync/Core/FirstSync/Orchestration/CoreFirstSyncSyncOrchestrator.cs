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

        foreach (var tableName in SyncTableNames.CoreFirstSync)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!handlersByTable.TryGetValue(tableName, out var handler))
            {
                logger.LogWarning(
                    "No first-sync handler registered for table {TableName}; skipping.",
                    tableName);
                continue;
            }

            var offset = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                IReadOnlyList<JsonElement> page;
                try
                {
                    page = await handler.ReadPageAsync(
                        offset,
                        SyncTableNames.CoreFirstSyncLimit,
                        cancellationToken);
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
                    break;
                }

                var batchId = Guid.NewGuid();
                var request = new CoreFirstSyncRequest
                {
                    CustomerId = customerId.ToString("D"),
                    BatchId = batchId.ToString("D"),
                    Changes = new Dictionary<string, List<JsonElement>>(StringComparer.OrdinalIgnoreCase)
                    {
                        [tableName] = [.. page],
                    },
                };

                ClinicHttpResult<CoreFirstSyncResponse> response;
                try
                {
                    response = await clinicApi.FirstSyncAsync(request, cancellationToken);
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
                        $"First sync API call failed for table {tableName}: {exception.Message}");
                }

                lastResponse = response.Data;
                if (!response.Succeeded || response.Data is null)
                {
                    return Fail(
                        registration,
                        state,
                        tableName,
                        offset,
                        postedCount,
                        lastResponse,
                        response.ErrorMessage ?? $"Clinic API first-sync failed for table {tableName}.");
                }

                if (response.Data.Errors is { Count: > 0 })
                {
                    return Fail(
                        registration,
                        state,
                        tableName,
                        offset,
                        postedCount,
                        lastResponse,
                        response.Data.Errors[0].Message ?? "Clinic first-sync returned row errors.");
                }

                postedCount += page.Count;
                state.LastTable = tableName;
                state.LastOffset = offset;
                stateStore.Write(registration, state);

                if (page.Count < SyncTableNames.CoreFirstSyncLimit)
                {
                    break;
                }

                offset += page.Count;
            }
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
