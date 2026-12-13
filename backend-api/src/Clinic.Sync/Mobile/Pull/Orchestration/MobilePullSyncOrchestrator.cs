using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;

namespace Clinic.Sync.Mobile.Pull.Orchestration;

public sealed class MobilePullSyncOrchestrator(
    IEnumerable<IMobilePullSyncTableHandler> handlers) : IMobilePullSyncOrchestrator
{
    private readonly Dictionary<string, IMobilePullSyncTableHandler> _handlersByTableName =
        handlers.ToDictionary(handler => handler.TableName, StringComparer.OrdinalIgnoreCase);

    public async Task HandleAsync(MobilePullSyncContext context, CancellationToken cancellationToken)
    {
        foreach (string tableName in MobilePullTableRegistry.OrderedTableNames)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_handlersByTableName.TryGetValue(tableName, out IMobilePullSyncTableHandler? handler))
                continue;

            await handler.ProcessAsync(context, cancellationToken);
        }
    }
}
