using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncRecallRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullRecallRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullRecallRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Recall> rows = await _db.Recalls
            .AsNoTracking()
            .Where(recall =>
                recall.CustomerId == context.CustomerId &&
                recall.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullRecallRecord>> changes = new(rows.Count);

        foreach (Recall recall in rows)
        {
            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(recall, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                    operation,
                    null,
                    recall.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullRecallRecord>(
                operation,
                Map(recall),
                null));
        }

        return changes;
    }

    private static MobilePullRecallRecord Map(Recall recall) =>
        new()
        {
            Id = recall.Id,
            ProviderId = recall.ProviderId,
            PatientId = recall.PatientId,
            ServiceCode = recall.ServiceCode,
            ServiceNameEn = recall.ServiceNameEn,
            ServiceNameAr = recall.ServiceNameAr,
            ServiceNameFr = recall.ServiceNameFr,
            Interval = recall.Interval,
            ReminderInterval = recall.ReminderInterval,
            Date = recall.Date,
            DueDate = recall.DueDate,
            Note = recall.Note,
            IsActive = recall.IsActive
        };
}
