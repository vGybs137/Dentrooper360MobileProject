using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Pull;

public sealed class CorePullSyncPatientRepository(ClinicDbContext db)
    : ICorePullSyncTableRepository<CorePushPatientPayload>
{
    private readonly ClinicDbContext _db = db;

    public SyncEntityType EntityType => SyncEntityType.Patient;

    public async Task<IReadOnlyList<(SyncEntityOperation Operation, CorePushPatientPayload Payload)>> LoadAsync(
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

        Dictionary<Guid, Patient> patients = await _db.Patients
            .AsNoTracking()
            .Where(patient => patient.CustomerId == context.CustomerId && ids.Contains(patient.Id))
            .ToDictionaryAsync(patient => patient.Id, cancellationToken);

        List<(SyncEntityOperation, CorePushPatientPayload)> rows = [];

        foreach (var item in context.OutboxItems.Where(item => item.EntityType == EntityType))
        {
            if (!CorePullPayloadMapper.HasTrustedAttribution(item))
                continue;

            CorePushPatientPayload? frozen = CorePullPayloadMapper.TryDeserialize<CorePushPatientPayload>(item.ClaimedPayload);
            if (frozen is not null)
            {
                rows.Add((item.Operation, frozen));
                continue;
            }

            if (!Guid.TryParse(item.EntityId, out Guid entityId) ||
                !patients.TryGetValue(entityId, out Patient? patient))
                continue;

            rows.Add((item.Operation, CorePullPayloadMapper.MapPatient(patient, item)));
        }

        return rows;
    }
}
