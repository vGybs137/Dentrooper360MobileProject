using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;

internal static class CorePullPersonBatch
{
    public const byte Create = 0;
    public const byte Update = 1;
    public const byte Delete = 2;

    public static CorePullPersonPreparation Prepare(SyncTableChanges changes)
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

    public static CorePullPersonPreparation Prepare(IReadOnlyList<(string Operation, JsonElement Payload)> rows)
    {
        var accepted = new List<CorePullPersonRow>();
        var rejections = new List<CorePullPersonRejection>();
        var mobileIds = new HashSet<string>(StringComparer.Ordinal);
        var coreIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (operation, payload) in rows)
        {
            var mapped = MapOperation(operation);
            var person = Deserialize(payload);
            var operationId = NullIfBlank(person.OperationId);
            var mobileId = NullIfBlank(person.MobileId);
            var coreId = NullIfBlank(person.CoreId);

            if (mapped is null)
            {
                rejections.Add(new CorePullPersonRejection(
                    mobileId,
                    coreId,
                    "INVALID_OPERATION",
                    "Person operation is not created, updated, or deleted.",
                    operationId));

                continue;
            }

            if (operationId is null)
            {
                rejections.Add(new CorePullPersonRejection(
                    mobileId,
                    coreId,
                    "OPERATION_ID_REQUIRED",
                    "Person row is missing operation_id."));

                continue;
            }

            if (mobileId is null)
            {
                rejections.Add(new CorePullPersonRejection(
                    null,
                    coreId,
                    "MISSING_MOBILE_ID",
                    "Person row is missing mobile_id.",
                    operationId));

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

            if (CorePullOperatorAttribution.RejectReason(person.OperatorCoreId) is { } attributionRejection)
            {
                rejections.Add(new CorePullPersonRejection(
                    mobileId,
                    coreId,
                    attributionRejection.Code,
                    attributionRejection.Message,
                    operationId));
                continue;
            }

            accepted.Add(new CorePullPersonRow(
                mapped.Value,
                operationId,
                mobileId,
                coreId,
                NullIfBlank(person.GenderId),
                NullIfBlank(person.BloodTypeId),
                NullIfBlank(person.TitleId),
                NullIfBlank(person.FirstName),
                NullIfBlank(person.FatherName),
                NullIfBlank(person.LastName),
                person.BirthDate?.ToDateTime(TimeOnly.MinValue),
                NullIfBlank(person.Address),
                NullIfBlank(person.CountryCode),
                NullIfBlank(person.PhoneNumber),
                NullIfBlank(person.EmailAddress),
                person.IsActive,
                NullIfBlank(person.ProfilePhoto)));
        }

        return new CorePullPersonPreparation(accepted, rejections);
    }

    private static CorePullPersonPayload Deserialize(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return new CorePullPersonPayload();
        }

        return payload.Deserialize<CorePullPersonPayload>() ?? new CorePullPersonPayload();
    }

    private static CorePullPersonRejection Duplicate(string mobileId, string? coreId, string? operationId = null) =>
        new(mobileId, coreId, "DUPLICATE_ROW", "Duplicate person row was removed before apply.", operationId);

    private static byte? MapOperation(string operation) => operation switch
    {
        "created" => Create,
        "updated" => Update,
        "deleted" => Delete,
        _ => null,
    };

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}

internal sealed record CorePullPersonRejection(
    string? MobileId,
    string? CoreId,
    string Code,
    string Message,
    string? OperationId = null);

internal sealed record CorePullPersonPreparation(
    IReadOnlyList<CorePullPersonRow> Rows,
    IReadOnlyList<CorePullPersonRejection> Rejections);
