using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Mobile.Pull.Context;

namespace Clinic.Sync.Mobile.Pull.Abstraction;

public abstract class MobilePullSyncTableHandlerBase<TRecord>(
    IMobilePullSyncTableRepository<TRecord> repository) : IMobilePullSyncTableHandler
{
    private readonly IMobilePullSyncTableRepository<TRecord> _repository = repository;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public abstract string TableName { get; }

    public async Task ProcessAsync(MobilePullSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        IReadOnlyList<MobilePullTableChange<TRecord>> rows =
            await _repository.LoadAsync(context, cancellationToken);

        if (rows.Count == 0)
            return;

        if (!context.Changes.TryGetValue(TableName, out SyncTableChanges? changes))
        {
            changes = new SyncTableChanges();
            context.Changes[TableName] = changes;
        }

        foreach (MobilePullTableChange<TRecord> row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (row.Operation)
            {
                case SyncEntityOperation.Created:
                    changes.Created.Add(JsonSerializer.SerializeToElement(row.Record!, JsonOptions));
                    break;
                case SyncEntityOperation.Updated:
                    changes.Updated.Add(JsonSerializer.SerializeToElement(row.Record!, JsonOptions));
                    break;
                case SyncEntityOperation.Deleted:
                    changes.Deleted.Add(JsonSerializer.SerializeToElement(row.DeletedId!, JsonOptions));
                    break;
            }
        }
    }
}
