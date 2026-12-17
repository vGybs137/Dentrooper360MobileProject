using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Core.Pull.Context;

namespace Clinic.Sync.Core.Pull.Abstraction;

public abstract class CorePullSyncTableHandlerBase<TPayload>(
    ICorePullSyncTableRepository<TPayload> repository) : ICorePullSyncTableHandler
{
    private readonly ICorePullSyncTableRepository<TPayload> _repository = repository;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public abstract string TableName { get; }

    public async Task ProcessAsync(CorePullSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        IReadOnlyList<(SyncEntityOperation Operation, TPayload Payload)> rows =
            await _repository.LoadAsync(context, cancellationToken);

        if (rows.Count == 0)
            return;

        if (!context.Changes.TryGetValue(TableName, out SyncTableChanges? changes))
        {
            changes = new SyncTableChanges();
            context.Changes[TableName] = changes;
        }

        foreach ((SyncEntityOperation operation, TPayload payload) in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            JsonElement element = JsonSerializer.SerializeToElement(payload, JsonOptions);

            switch (operation)
            {
                case SyncEntityOperation.Created:
                    changes.Created.Add(element);
                    context.Results.AddCreated();
                    break;
                case SyncEntityOperation.Updated:
                    changes.Updated.Add(element);
                    context.Results.AddUpdated();
                    break;
                case SyncEntityOperation.Deleted:
                    changes.Deleted.Add(element);
                    context.Results.AddDeleted();
                    break;
            }
        }
    }
}
