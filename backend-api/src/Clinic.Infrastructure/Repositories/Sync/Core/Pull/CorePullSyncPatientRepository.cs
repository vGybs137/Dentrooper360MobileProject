using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Tables.Patients;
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
            if (!HasTrustedAttribution(item) ||
                !Guid.TryParse(item.EntityId, out Guid entityId) ||
                !patients.TryGetValue(entityId, out Patient? patient))
                continue;

            rows.Add((item.Operation, Map(patient, item)));
        }

        return rows;
    }

    private static CorePushPatientPayload Map(Patient patient, CorePullOutboxItem item)
    {
        return new CorePushPatientPayload
        {
            MobileId = patient.Id.ToString(),
            CoreId = patient.CoreId,
            CreatedAt = patient.CreatedAt,
            UpdatedAt = patient.UpdatedAt,
            DeletedAt = patient.DeletedAt,
            PersonId = patient.PersonId.ToString(),
            CurrencyId = CoreSyncIdHelper.TryGetCoreId(patient.CurrencyId ?? string.Empty, out string currencyCoreId)
                ? currencyCoreId
                : null,
            IsVip = patient.IsVip,
            FileDate = patient.FileDate,
            ReferralSource = patient.ReferralSource,
            Balance = patient.Balance,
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
