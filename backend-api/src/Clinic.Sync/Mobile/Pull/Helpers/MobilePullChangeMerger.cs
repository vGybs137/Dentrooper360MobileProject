using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Helpers;

public static class MobilePullChangeMerger
{
    public static void Merge<TRecord>(
        SyncTableChanges target,
        IEnumerable<MobilePullTableChange<TRecord>> incoming,
        JsonSerializerOptions jsonOptions)
    {
        HashSet<string> createdIds = ExtractRecordIds(target.Created);
        HashSet<string> updatedIds = ExtractRecordIds(target.Updated);
        HashSet<string> deletedIds = ExtractDeletedIds(target.Deleted);

        foreach (MobilePullTableChange<TRecord> change in incoming)
        {
            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    MergeCreated(target, change.Record!, jsonOptions, createdIds, updatedIds, deletedIds);
                    break;
                case SyncEntityOperation.Updated:
                    MergeUpdated(target, change.Record!, jsonOptions, createdIds, updatedIds, deletedIds);
                    break;
                case SyncEntityOperation.Deleted:
                    MergeDeleted(target, change.DeletedId!, deletedIds, createdIds, updatedIds);
                    break;
            }
        }
    }

    private static void MergeCreated<TRecord>(
        SyncTableChanges target,
        TRecord record,
        JsonSerializerOptions jsonOptions,
        HashSet<string> createdIds,
        HashSet<string> updatedIds,
        HashSet<string> deletedIds)
    {
        string id = ExtractRecordId(record, jsonOptions);

        if (deletedIds.Contains(id) || createdIds.Contains(id) || updatedIds.Contains(id))
            return;

        target.Created.Add(SerializeRecord(record, jsonOptions));
        createdIds.Add(id);
    }

    private static void MergeUpdated<TRecord>(
        SyncTableChanges target,
        TRecord record,
        JsonSerializerOptions jsonOptions,
        HashSet<string> createdIds,
        HashSet<string> updatedIds,
        HashSet<string> deletedIds)
    {
        string id = ExtractRecordId(record, jsonOptions);

        if (deletedIds.Contains(id) || createdIds.Contains(id) || updatedIds.Contains(id))
            return;

        target.Updated.Add(SerializeRecord(record, jsonOptions));
        updatedIds.Add(id);
    }

    private static void MergeDeleted(
        SyncTableChanges target,
        string id,
        HashSet<string> deletedIds,
        HashSet<string> createdIds,
        HashSet<string> updatedIds)
    {
        if (deletedIds.Contains(id))
            return;

        RemoveRecordId(target.Created, createdIds, id);
        RemoveRecordId(target.Updated, updatedIds, id);

        target.Deleted.Add(JsonSerializer.SerializeToElement(id));
        deletedIds.Add(id);
    }

    private static void RemoveRecordId(
        List<JsonElement> records,
        HashSet<string> ids,
        string id)
    {
        for (int index = records.Count - 1; index >= 0; index--)
        {
            if (!TryGetRecordId(records[index], out string recordId) || recordId != id)
                continue;

            records.RemoveAt(index);
            ids.Remove(id);
        }
    }

    private static HashSet<string> ExtractRecordIds(IEnumerable<JsonElement> records)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonElement record in records)
        {
            if (TryGetRecordId(record, out string id))
                ids.Add(id);
        }

        return ids;
    }

    private static HashSet<string> ExtractDeletedIds(IEnumerable<JsonElement> deleted)
    {
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonElement element in deleted)
        {
            if (TryGetDeletedId(element, out string id))
                ids.Add(id);
        }

        return ids;
    }

    private static JsonElement SerializeRecord<TRecord>(TRecord record, JsonSerializerOptions jsonOptions)
    {
        JsonElement element = JsonSerializer.SerializeToElement(record, jsonOptions);
        if (record is MobilePullPatientRecord { IncludeProfilePhoto: false })
            return RemoveProperty(element, "profile_photo");

        return element;
    }

    private static JsonElement RemoveProperty(JsonElement element, string name)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (property.NameEquals(name))
                    continue;

                property.WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        using JsonDocument document = JsonDocument.Parse(stream.ToArray());
        return document.RootElement.Clone();
    }

    private static string ExtractRecordId<TRecord>(TRecord record, JsonSerializerOptions jsonOptions)
    {
        JsonElement element = JsonSerializer.SerializeToElement(record, jsonOptions);

        if (!TryGetRecordId(element, out string id))
            throw new InvalidOperationException("Mobile pull record is missing an id field.");

        return id;
    }

    private static bool TryGetRecordId(JsonElement record, out string id)
    {
        if (!record.TryGetProperty("id", out JsonElement idElement))
        {
            id = string.Empty;
            return false;
        }

        id = idElement.ValueKind switch
        {
            JsonValueKind.String => idElement.GetString() ?? string.Empty,
            _ => idElement.ToString()
        };

        return !string.IsNullOrWhiteSpace(id);
    }

    private static bool TryGetDeletedId(JsonElement element, out string id)
    {
        id = element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            _ => element.ToString()
        };

        return !string.IsNullOrWhiteSpace(id);
    }
}
