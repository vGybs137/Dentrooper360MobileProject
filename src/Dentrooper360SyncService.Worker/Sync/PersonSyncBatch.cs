using System.Globalization;
using System.Text.Json;
using Dentrooper360SyncService.Clinic;

namespace Dentrooper360SyncService.Sync;

internal static class PersonSyncBatch
{
    public const byte Create = 0;
    public const byte Update = 1;
    public const byte Delete = 2;

    public static PersonSyncPreparation Prepare(SyncTableChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var rows = new List<(string Operation, JsonElement Payload)>(
            changes.Created.Count + changes.Updated.Count + changes.Deleted.Count);

        foreach (var payload in changes.Created)
        {
            rows.Add(("created", payload));
        }

        foreach (var payload in changes.Updated)
        {
            rows.Add(("updated", payload));
        }

        foreach (var payload in changes.Deleted)
        {
            rows.Add(("deleted", payload));
        }

        return Prepare(rows);
    }

    public static PersonSyncPreparation Prepare(IReadOnlyList<(string Operation, JsonElement Payload)> rows)
    {
        var accepted = new List<PersonSyncRow>();
        var rejections = new List<PersonSyncRejection>();
        var mobileIds = new HashSet<string>(StringComparer.Ordinal);
        var coreIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (operation, payload) in rows)
        {
            var mobileId = ReadString(payload, "mobile_id", "MobileId");
            var coreId = NullIfBlank(ReadString(payload, "core_id", "CoreId"));
            var mapped = MapOperation(operation);

            if (mapped is null)
            {
                rejections.Add(new PersonSyncRejection(
                    mobileId,
                    coreId,
                    "INVALID_OPERATION",
                    "Person operation is not created, updated, or deleted."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(mobileId))
            {
                rejections.Add(new PersonSyncRejection(
                    null,
                    coreId,
                    "MISSING_MOBILE_ID",
                    "Person row is missing mobile_id."));
                continue;
            }

            if (!mobileIds.Add(mobileId))
            {
                rejections.Add(Duplicate(mobileId, coreId));
                continue;
            }

            if (coreId is not null && !coreIds.Add(coreId))
            {
                mobileIds.Remove(mobileId);
                rejections.Add(Duplicate(mobileId, coreId));
                continue;
            }

            accepted.Add(new PersonSyncRow(
                mapped.Value,
                mobileId,
                coreId,
                ReadString(payload, "gender_id", "GenderId"),
                ReadString(payload, "blood_type_id", "BloodTypeId"),
                ReadString(payload, "title_id", "TitleId"),
                ReadString(payload, "first_name", "FirstName"),
                ReadString(payload, "father_name", "FatherName"),
                ReadString(payload, "last_name", "LastName"),
                ReadDate(payload),
                ReadString(payload, "address", "Address"),
                ReadString(payload, "country_code", "CountryCode"),
                ReadString(payload, "phone_number", "PhoneNumber"),
                ReadString(payload, "email_address", "EmailAddress"),
                ReadBool(payload),
                ReadString(payload, "profile_photo", "ProfilePhoto")));
        }

        return new PersonSyncPreparation(accepted, rejections);
    }

    private static PersonSyncRejection Duplicate(string mobileId, string? coreId) =>
        new(mobileId, coreId, "DUPLICATE_ROW", "Duplicate person row was removed before apply.");

    private static byte? MapOperation(string operation) => operation switch
    {
        "created" => Create,
        "updated" => Update,
        "deleted" => Delete,
        _ => null,
    };

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static string? ReadString(JsonElement payload, string snakeName, string pascalName)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!payload.TryGetProperty(snakeName, out var value) && !payload.TryGetProperty(pascalName, out value))
        {
            return null;
        }

        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static DateTime? ReadDate(JsonElement payload)
    {
        var text = ReadString(payload, "birth_date", "BirthDate");
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.ToDateTime(TimeOnly.MinValue)
            : null;
    }

    private static bool? ReadBool(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!payload.TryGetProperty("is_active", out var value) && !payload.TryGetProperty("IsActive", out value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number when value.TryGetInt32(out var number) => number != 0,
            _ => null,
        };
    }
}

internal sealed record PersonSyncRejection(
    string? MobileId,
    string? CoreId,
    string Code,
    string Message);

internal sealed record PersonSyncPreparation(
    IReadOnlyList<PersonSyncRow> Rows,
    IReadOnlyList<PersonSyncRejection> Rejections);
