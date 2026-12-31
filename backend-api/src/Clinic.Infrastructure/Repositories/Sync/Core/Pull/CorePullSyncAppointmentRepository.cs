using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Tables.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Pull;

public sealed class CorePullSyncAppointmentRepository(ClinicDbContext db)
    : ICorePullSyncTableRepository<CorePushAppointmentPayload>
{
    private readonly ClinicDbContext _db = db;

    public SyncEntityType EntityType => SyncEntityType.Appointment;

    public async Task<IReadOnlyList<(SyncEntityOperation Operation, CorePushAppointmentPayload Payload)>> LoadAsync(
        CorePullSyncContext context,
        CancellationToken cancellationToken)
    {
        Guid[] ids = [.. context.OutboxItems
            .Where(item => item.EntityType == EntityType)
            .Select(item => Guid.TryParse(item.EntityId, out Guid id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)];

        if (ids.Length == 0)
            return [];

        Dictionary<Guid, Appointment> appointments = await _db.Appointments
            .AsNoTracking()
            .Where(appointment => appointment.CustomerId == context.CustomerId && ids.Contains(appointment.Id))
            .ToDictionaryAsync(appointment => appointment.Id, cancellationToken);

        List<(SyncEntityOperation, CorePushAppointmentPayload)> rows = [];

        foreach (var item in context.OutboxItems.Where(item => item.EntityType == EntityType))
        {
            if (!HasTrustedAttribution(item) ||
                !Guid.TryParse(item.EntityId, out Guid entityId) ||
                !appointments.TryGetValue(entityId, out Appointment? appointment))
                continue;

            rows.Add((item.Operation, Map(appointment, item)));
        }

        return rows;
    }

    private static CorePushAppointmentPayload Map(Appointment appointment, CorePullOutboxItem item)
    {
        return new CorePushAppointmentPayload
        {
            MobileId = appointment.Id.ToString(),
            CoreId = appointment.CoreId,
            CreatedAt = appointment.CreatedAt,
            UpdatedAt = appointment.UpdatedAt,
            DeletedAt = appointment.DeletedAt,
            ProviderId = CoreSyncIdHelper.TryGetCoreId(appointment.ProviderId, out string providerCoreId)
                ? providerCoreId
                : appointment.ProviderId,
            PatientId = appointment.PatientId?.ToString(),
            TypeId = CoreSyncIdHelper.TryGetCoreId(appointment.TypeId ?? string.Empty, out string typeCoreId)
                ? typeCoreId
                : null,
            LocationId = CoreSyncIdHelper.TryGetCoreId(appointment.LocationId ?? string.Empty, out string locationCoreId)
                ? locationCoreId
                : null,
            Subject = appointment.Subject,
            Status = appointment.Status,
            Description = appointment.Description,
            StartTime = appointment.StartTime,
            EndTime = appointment.EndTime,
            OperatorId = item.OperatorId?.ToString("D"),
            OperatorCoreId = item.OperatorCoreId,
            OperatorSessionId = item.OperatorSessionId?.ToString("D"),
            BranchId = item.BranchId?.ToString("D")
        };
    }

    private static bool HasTrustedAttribution(CorePullOutboxItem item) =>
        item.OperatorId is not null &&
        item.OperatorSessionId is not null &&
        !string.IsNullOrWhiteSpace(item.OperatorCoreId) &&
        item.OperatorCoreId != "-1";
}
