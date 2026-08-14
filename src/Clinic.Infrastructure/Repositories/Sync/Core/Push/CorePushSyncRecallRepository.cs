using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Recalls;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncRecallRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushRecallSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushRecallSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        string[] recallIds = [.. syncEntities
            .Select(entity => entity.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        string[] providerIds = DistinctIds(syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .Select(entity => entity.ProviderId));

        Guid[] patientIds = [.. syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .Select(entity => entity.PatientId)
            .Distinct()];

        var recallsById = await _db.Recalls
            .Where(recall =>
                recall.CustomerId == context.CustomerId &&
                recallIds.Contains(recall.Id))
            .ToDictionaryAsync(
                recall => recall.Id,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        HashSet<string> validProviderIds = providerIds.Length == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _db.Providers
                .Where(provider =>
                    provider.CustomerId == context.CustomerId &&
                    provider.DeletedAt == null &&
                    providerIds.Contains(provider.Id))
                .Select(provider => provider.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        HashSet<Guid> validPatientIds = patientIds.Length == 0
            ? []
            : (await _db.Patients
                .Where(patient =>
                    patient.CustomerId == context.CustomerId &&
                    patient.DeletedAt == null &&
                    patientIds.Contains(patient.Id))
                .Select(patient => patient.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet();

        foreach (CorePushRecallSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (!validProviderIds.Contains(entity.ProviderId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_RECALL_PROVIDER_NOT_FOUND",
                        Message = $"Recall with core_id '{entity.CoreId}' references provider_id '{entity.ProviderId}' that does not exist."
                    });
                    continue;
                }

                if (!validPatientIds.Contains(entity.PatientId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_RECALL_PATIENT_NOT_FOUND",
                        Message = $"Recall with core_id '{entity.CoreId}' references patient_id '{entity.PatientId}' that does not exist."
                    });
                    continue;
                }
            }

            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, recallsById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, recallsById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, recallsById);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushRecallSyncEntity entity, Dictionary<string, Recall> recallsById)
    {
        if (recallsById.TryGetValue(entity.Id, out var existingRecall))
        {
            ApplyValues(existingRecall, entity, context, isUpdate: true);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Recall create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
            return;
        }

        Recall recall = Create(context, entity);
        context.Results.AddCreated();
        _db.Add(recall);
        recallsById.Add(entity.Id, recall);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushRecallSyncEntity entity, Dictionary<string, Recall> recallsById)
    {
        if (!recallsById.TryGetValue(entity.Id, out var existingRecall))
        {
            Recall recall = Create(context, entity);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Recall update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
            _db.Add(recall);
            recallsById.Add(entity.Id, recall);
            return;
        }

        ApplyValues(existingRecall, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushRecallSyncEntity entity, Dictionary<string, Recall> recallsById)
    {
        if (!recallsById.TryGetValue(entity.Id, out var recall))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Recall delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        recall.DeletedAt = context.SyncTimestamp;
        recall.DeletedByProviderId = SyncServerScope.ServerId;
        context.Results.AddDeleted();
    }

    private static Recall Create(CorePushSyncContext context, CorePushRecallSyncEntity entity)
    {
        Recall recall = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(recall, entity, context, isUpdate: false);
        return recall;
    }

    private static void ApplyValues(Recall recall, CorePushRecallSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        recall.CoreId = entity.CoreId;
        recall.ProviderId = entity.ProviderId;
        recall.PatientId = entity.PatientId;
        recall.ServiceCode = entity.ServiceCode;
        recall.ServiceNameEn = entity.ServiceNameEn;
        recall.ServiceNameAr = entity.ServiceNameAr;
        recall.ServiceNameFr = entity.ServiceNameFr;
        recall.Interval = entity.Interval;
        recall.ReminderInterval = entity.ReminderInterval;
        recall.Date = entity.Date;
        recall.DueDate = entity.DueDate;
        recall.Note = entity.Note;
        recall.IsActive = entity.IsActive;
        recall.DeletedAt = null;
        recall.DeletedByProviderId = null;

        if (isUpdate)
        {
            recall.UpdatedAt = context.SyncTimestamp;
            recall.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }

    private static string[] DistinctIds(IEnumerable<string?> ids)
    {
        return [.. ids
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }
}
