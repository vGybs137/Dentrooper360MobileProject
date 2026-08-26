using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Common.Serialization;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Abstraction;

public abstract class MobilePushSyncTableHandlerBase<TRecord>(
    IMobilePushSyncTableRepository<TRecord> repository) : IMobilePushSyncTableHandler
{
    private readonly IMobilePushSyncTableRepository<TRecord> _repository = repository;

    private static readonly JsonSerializerOptions JsonOptions = MobileSyncJsonSerializerOptions.Create();

    public abstract string TableName { get; }

    public async Task ProcessAsync(MobilePushSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.Changes.TryGetValue(TableName, out SyncTableChanges? changes))
            return;

        List<MobilePushTableChange<TRecord>> operations = [];

        foreach (JsonElement record in changes.Created)
        {
            TRecord payload = DeserializeRecord(record, SyncEntityOperation.Created);
            operations.Add(new MobilePushTableChange<TRecord>(SyncEntityOperation.Created, payload, null));
        }

        foreach (JsonElement record in changes.Updated)
        {
            TRecord payload = DeserializeRecord(record, SyncEntityOperation.Updated);
            operations.Add(new MobilePushTableChange<TRecord>(SyncEntityOperation.Updated, payload, null));
        }

        foreach (JsonElement deletedId in changes.Deleted)
        {
            string? id = DeserializeDeletedId(deletedId);

            if (!string.IsNullOrWhiteSpace(id))
                operations.Add(new MobilePushTableChange<TRecord>(SyncEntityOperation.Deleted, default, id));
        }

        if (operations.Count == 0)
            return;

        await _repository.ApplyAsync(context, operations, cancellationToken);
    }

    private TRecord DeserializeRecord(JsonElement record, SyncEntityOperation operation)
    {
        try
        {
            TRecord? payload = record.Deserialize<TRecord>(JsonOptions);
            if (payload is not null)
                return payload;
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"Failed to deserialize {operation.ToString().ToLowerInvariant()} record for table '{TableName}'. " +
                "Ensure ids are GUIDs and date fields are unix milliseconds.",
                exception);
        }

        throw new InvalidOperationException(
            $"Failed to deserialize {operation.ToString().ToLowerInvariant()} record for table '{TableName}'.");
    }

    private static string? DeserializeDeletedId(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => element.ToString()
        };
    }
}
