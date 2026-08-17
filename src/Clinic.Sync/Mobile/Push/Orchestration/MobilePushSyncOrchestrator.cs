using Clinic.Sync.Mobile.Pull.Orchestration;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Orchestration;

public interface IMobilePushSyncOrchestrator
{
    Task HandleAsync(MobilePushSyncContext context, CancellationToken cancellationToken);
}

public sealed class MobilePushSyncOrchestrator(
    IEnumerable<IMobilePushSyncTableHandler> handlers,
    IMobilePushSyncOutboxRepository outboxRepository) : IMobilePushSyncOrchestrator
{
    private readonly Dictionary<string, IMobilePushSyncTableHandler> _handlersByTableName =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);
    private readonly IMobilePushSyncOutboxRepository _outboxRepository = outboxRepository;

    public async Task HandleAsync(MobilePushSyncContext context, CancellationToken cancellationToken)
    {
        foreach (string tableName in MobilePullTableRegistry.OrderedTableNames)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!context.Changes.ContainsKey(tableName))
                continue;

            if (!_handlersByTableName.TryGetValue(tableName, out IMobilePushSyncTableHandler? handler))
                continue;

            await handler.ProcessAsync(context, cancellationToken);
        }

        await _outboxRepository.EnqueueAsync(context, cancellationToken);
    }
}
