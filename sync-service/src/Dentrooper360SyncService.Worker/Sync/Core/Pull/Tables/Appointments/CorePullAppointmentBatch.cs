using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;

internal static class CorePullAppointmentBatch
{
    public const byte Create = 0;
    public const byte Update = 1;
    public const byte Delete = 2;

    public static CorePullAppointmentPreparation Prepare(SyncTableChanges changes)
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

    public static CorePullAppointmentPreparation Prepare(IReadOnlyList<(string Operation, JsonElement Payload)> rows)
    {
        var accepted = new List<CorePullAppointmentRow>();
        var rejections = new List<CorePullAppointmentRejection>();
        var mobileIds = new HashSet<string>(StringComparer.Ordinal);
        var coreIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (operation, payload) in rows)
        {
            var mapped = MapOperation(operation);
            var appointment = Deserialize(payload);
            var operationId = NullIfBlank(appointment.OperationId);
            var mobileId = NullIfBlank(appointment.MobileId);
            var coreId = NullIfBlank(appointment.CoreId);

            if (mapped is null)
            {
                rejections.Add(new CorePullAppointmentRejection(
                    mobileId,
                    coreId,
                    "INVALID_OPERATION",
                    "Appointment operation is not created, updated, or deleted.",
                    operationId));

                continue;
            }

            if (operationId is null)
            {
                rejections.Add(new CorePullAppointmentRejection(
                    mobileId,
                    coreId,
                    "OPERATION_ID_REQUIRED",
                    "Appointment row is missing operation_id."));

                continue;
            }

            if (mobileId is null)
            {
                rejections.Add(new CorePullAppointmentRejection(
                    null,
                    coreId,
                    "MISSING_MOBILE_ID",
                    "Appointment row is missing mobile_id.",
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

            if (CorePullOperatorAttribution.RejectReason(appointment.OperatorCoreId) is { } attributionRejection)
            {
                rejections.Add(new CorePullAppointmentRejection(
                    mobileId,
                    coreId,
                    attributionRejection.Code,
                    attributionRejection.Message,
                    operationId));
                continue;
            }

            accepted.Add(new CorePullAppointmentRow(
                mapped.Value,
                operationId,
                mobileId,
                coreId,
                NullIfBlank(appointment.ProviderId),
                NullIfBlank(appointment.PatientId),
                NullIfBlank(appointment.TypeId),
                NullIfBlank(appointment.LocationId),
                NullIfBlank(appointment.Subject),
                NullIfBlank(appointment.Status),
                NullIfBlank(appointment.Description),
                appointment.StartTime,
                appointment.EndTime));
        }

        return new CorePullAppointmentPreparation(accepted, rejections);
    }

    private static CorePullAppointmentPayload Deserialize(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return new CorePullAppointmentPayload();
        }

        return payload.Deserialize<CorePullAppointmentPayload>() ?? new CorePullAppointmentPayload();
    }

    private static CorePullAppointmentRejection Duplicate(string mobileId, string? coreId, string? operationId = null) =>
        new(mobileId, coreId, "DUPLICATE_ROW", "Duplicate appointment row was removed before apply.", operationId);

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

internal sealed record CorePullAppointmentRejection(
    string? MobileId,
    string? CoreId,
    string Code,
    string Message,
    string? OperationId = null);

internal sealed record CorePullAppointmentPreparation(
    IReadOnlyList<CorePullAppointmentRow> Rows,
    IReadOnlyList<CorePullAppointmentRejection> Rejections);
