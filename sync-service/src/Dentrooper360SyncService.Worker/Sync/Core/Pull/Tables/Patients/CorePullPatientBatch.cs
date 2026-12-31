using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;

internal static class CorePullPatientBatch
{
    public const byte Create = 0;
    public const byte Update = 1;
    public const byte Delete = 2;

    public static CorePullPatientPreparation Prepare(SyncTableChanges changes)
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

    public static CorePullPatientPreparation Prepare(IReadOnlyList<(string Operation, JsonElement Payload)> rows)
    {
        var accepted = new List<CorePullPatientRow>();
        var rejections = new List<CorePullPatientRejection>();
        var mobileIds = new HashSet<string>(StringComparer.Ordinal);
        var coreIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (operation, payload) in rows)
        {
            var mapped = MapOperation(operation);
            var patient = Deserialize(payload);
            var operationId = NullIfBlank(patient.OperationId);
            var mobileId = NullIfBlank(patient.MobileId);
            var coreId = NullIfBlank(patient.CoreId);

            if (mapped is null)
            {
                rejections.Add(new CorePullPatientRejection(
                    mobileId,
                    coreId,
                    "INVALID_OPERATION",
                    "Patient operation is not created, updated, or deleted.",
                    operationId));

                continue;
            }

            if (operationId is null)
            {
                rejections.Add(new CorePullPatientRejection(
                    mobileId,
                    coreId,
                    "OPERATION_ID_REQUIRED",
                    "Patient row is missing operation_id."));

                continue;
            }

            if (mobileId is null)
            {
                rejections.Add(new CorePullPatientRejection(
                    null,
                    coreId,
                    "MISSING_MOBILE_ID",
                    "Patient row is missing mobile_id.",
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

            if (CorePullOperatorAttribution.RejectReason(patient.OperatorCoreId) is { } attributionRejection)
            {
                rejections.Add(new CorePullPatientRejection(
                    mobileId,
                    coreId,
                    attributionRejection.Code,
                    attributionRejection.Message,
                    operationId));
                continue;
            }

            accepted.Add(new CorePullPatientRow(
                mapped.Value,
                operationId,
                mobileId,
                coreId,
                NullIfBlank(patient.PersonId),
                NullIfBlank(patient.CurrencyId),
                patient.IsVip,
                patient.FileDate,
                NullIfBlank(patient.ReferralSource),
                patient.Balance));
        }

        return new CorePullPatientPreparation(accepted, rejections);
    }

    private static CorePullPatientPayload Deserialize(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return new CorePullPatientPayload();
        }

        return payload.Deserialize<CorePullPatientPayload>() ?? new CorePullPatientPayload();
    }

    private static CorePullPatientRejection Duplicate(string mobileId, string? coreId, string? operationId = null) =>
        new(mobileId, coreId, "DUPLICATE_ROW", "Duplicate patient row was removed before apply.", operationId);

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

internal sealed record CorePullPatientRejection(
    string? MobileId,
    string? CoreId,
    string Code,
    string Message,
    string? OperationId = null);

internal sealed record CorePullPatientPreparation(
    IReadOnlyList<CorePullPatientRow> Rows,
    IReadOnlyList<CorePullPatientRejection> Rejections);
