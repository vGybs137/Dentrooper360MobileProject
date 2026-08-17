using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Abstraction;

public abstract class MobilePushSyncTableHandlerBase<TRecord>(
    IMobilePushSyncTableRepository<TRecord> repository) : IMobilePushSyncTableHandler
{
    private readonly IMobilePushSyncTableRepository<TRecord> _repository = repository;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public abstract string TableName { get; }

    public async Task ProcessAsync(MobilePushSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.Changes.TryGetValue(TableName, out SyncTableChanges? changes))
            return;

        List<MobilePushTableChange<TRecord>> operations = [];

        foreach (JsonElement record in changes.Created)
        {
            if (TryDeserialize(record, out TRecord? payload))
                operations.Add(new MobilePushTableChange<TRecord>(SyncEntityOperation.Created, payload, null));
        }

        foreach (JsonElement record in changes.Updated)
        {
            if (TryDeserialize(record, out TRecord? payload))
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

    private static bool TryDeserialize(JsonElement record, out TRecord? payload)
    {
        try
        {
            payload = record.Deserialize<TRecord>(JsonOptions);
            return payload is not null;
        }
        catch (JsonException)
        {
            payload = default;
            return false;
        }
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
