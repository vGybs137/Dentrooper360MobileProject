using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Common.Serialization;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Helpers;

namespace Clinic.Sync.Mobile.Pull.Abstraction;

public abstract class MobilePullSyncTableHandlerBase<TRecord>(
    IMobilePullSyncTableRepository<TRecord> repository) : IMobilePullSyncTableHandler
{
    private readonly IMobilePullSyncTableRepository<TRecord> _repository = repository;

    private static readonly JsonSerializerOptions JsonOptions = MobileSyncJsonSerializerOptions.Create();

    public abstract string TableName { get; }

    public async Task ProcessAsync(MobilePullSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.PatientAfterId is not null
            && !string.Equals(TableName, SyncTableNames.Patients, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        List<MobilePullTableChange<TRecord>> rows = [];

        rows.AddRange(await _repository.LoadAsync(context, cancellationToken));

        if (context.Migration.RequiresFullSync(TableName))
            rows.AddRange(await _repository.LoadAllAsync(context, cancellationToken));

        if (context.Migration.TryGetColumns(TableName, out IReadOnlyList<string>? columns))
        {
            rows.AddRange(await _repository.LoadForMigrationColumnsAsync(
                context,
                columns,
                cancellationToken));
        }

        if (rows.Count == 0)
            return;

        if (!context.Changes.TryGetValue(TableName, out SyncTableChanges? changes))
        {
            changes = new SyncTableChanges();
            context.Changes[TableName] = changes;
        }

        MobilePullChangeMerger.Merge(changes, rows, JsonOptions);
    }
}
