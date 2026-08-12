using Clinic.Contracts.Common;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;

namespace Clinic.Sync.Core.Push.Orchestration;

public sealed class CorePushSyncOrchestrator : ICorePushSyncOrchestrator
{
    private readonly Dictionary<string, ICorePushSyncTableHandler> _handlersByTableName;

    public CorePushSyncOrchestrator(IEnumerable<ICorePushSyncTableHandler> handlers)
    {
        ICorePushSyncTableHandler[] handlerList = [.. handlers];

        _handlersByTableName = handlerList.ToDictionary(
            handler => handler.TableName,
            StringComparer.OrdinalIgnoreCase);
    }

    public async Task HandleAsync(CorePushSyncContext context, CancellationToken cancellationToken = default)
    {
        foreach (CorePushTableDefinition table in CorePushTableRegistry.OrderedTableDefinitions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!context.Changes.ContainsKey(table.Definition.TableName))
                continue;

            if (!_handlersByTableName.TryGetValue(table.Definition.TableName, out var handler))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_SYNC_TABLE_HANDLER_NOT_REGISTERED",
                    Message = $"No core push table handler registered for table {table.Definition.TableName}"
                });

                continue;
            }

            try
            {
                await handler.ProcessAsync(context, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_SYNC_TABLE_HANDLER_FAILED",
                    Message = exception.Message
                });

                throw;
            }
        }
    }
}
