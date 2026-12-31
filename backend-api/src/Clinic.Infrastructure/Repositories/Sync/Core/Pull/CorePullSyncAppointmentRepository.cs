using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;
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
            if (!CorePullPayloadMapper.HasTrustedAttribution(item))
                continue;

            CorePushAppointmentPayload? frozen = CorePullPayloadMapper.TryDeserialize<CorePushAppointmentPayload>(item.ClaimedPayload);
            if (frozen is not null)
            {
                rows.Add((item.Operation, frozen));
                continue;
            }

            if (!Guid.TryParse(item.EntityId, out Guid entityId) ||
                !appointments.TryGetValue(entityId, out Appointment? appointment))
                continue;

            rows.Add((item.Operation, CorePullPayloadMapper.MapAppointment(appointment, item)));
        }

        return rows;
    }
}
