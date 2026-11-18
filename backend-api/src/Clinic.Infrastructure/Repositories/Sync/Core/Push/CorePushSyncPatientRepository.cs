using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Patients;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPatientRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPatientSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPatientSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

        Guid[] patientIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        Guid[] personIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PersonId));
        string[] currencyIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.CurrencyId));

        var patientsById = await CorePushLookups.LoadByGuidId(
            _db.Patients,
            context.CustomerId,
            patientIds,
            cancellationToken);

        HashSet<Guid> validPersonIds = await CorePushLookups.LoadValidGuidIds(
            _db.Persons,
            context.CustomerId,
            personIds,
            cancellationToken);
        HashSet<string> validCurrencyIds = await CorePushLookups.LoadValidStringIds(
            _db.Currencies,
            context.CustomerId,
            currencyIds,
            cancellationToken);

        foreach (CorePushPatientSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                if (!validPersonIds.Contains(entity.PersonId))
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = "CORE_PUSH_PATIENT_PERSON_NOT_FOUND",
                        Message = $"Patient with mobile_id '{entity.Id}' references person_id '{entity.PersonId}' that does not exist."
                    });
                    continue;
                }

                entity.CurrencyId = CorePushLookups.ClearMissingOptional(
                    context,
                    entity.CurrencyId,
                    validCurrencyIds,
                    "CORE_PUSH_PATIENT_CURRENCY_NOT_FOUND",
                    $"Patient with mobile_id '{entity.Id}' references currency_id '{entity.CurrencyId}' that does not exist, so currency_id was left empty.");
            }

            CorePushGuidKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                patientsById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                patient => _db.Add(patient),
                "Patient");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushPatientSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
        Guid[] patientIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        Guid[] personIds = CorePushLookups.DistinctIds(
            syncEntities
                .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
                .Select(entity => entity.PersonId));
        string[] currencyIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.CurrencyId));

        var patientsById = await CorePushLookups.LoadByGuidId(
            _db.Patients,
            context.CustomerId,
            patientIds,
            cancellationToken);

        HashSet<Guid> validPersonIds = await CorePushLookups.LoadValidGuidIds(
            _db.Persons,
            context.CustomerId,
            personIds,
            cancellationToken);
        HashSet<string> validCurrencyIds = await CorePushLookups.LoadValidStringIds(
            _db.Currencies,
            context.CustomerId,
            currencyIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Patient> rows = new(syncEntities.Count);

        foreach (CorePushPatientSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            if (!validPersonIds.Contains(entity.PersonId))
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_PATIENT_PERSON_NOT_FOUND",
                    Message = $"Patient with mobile_id '{entity.Id}' references person_id '{entity.PersonId}' that does not exist."
                });
                continue;
            }

            entity.CurrencyId = CorePushLookups.ClearMissingOptional(
                context,
                entity.CurrencyId,
                validCurrencyIds,
                "CORE_PUSH_PATIENT_CURRENCY_NOT_FOUND",
                $"Patient with mobile_id '{entity.Id}' references currency_id '{entity.CurrencyId}' that does not exist, so currency_id was left empty.");

            if (patientsById.TryGetValue(entity.Id, out Patient? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Patient created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            patientsById[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "patients",
            CoreFirstSyncBulkColumns.Patients,
            rows,
            patient =>
            [
                patient.Id,
                patient.CoreId,
                patient.CustomerId,
                patient.PersonId,
                patient.CurrencyId,
                patient.IsVip,
                patient.FileDate,
                patient.ReferralSource,
                patient.Balance,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    patient.CreatedByProviderId,
                    patient.UpdatedByProviderId,
                    patient.DeletedByProviderId,
                    patient.CreatedAt,
                    patient.UpdatedAt,
                    patient.DeletedAt,
                    patient.LastSyncedAt,
                    patient.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static Patient Create(CorePushSyncContext context, CorePushPatientSyncEntity entity)
    {
        Patient patient = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(patient, entity, context, isUpdate: false);
        return patient;
    }

    private static void ApplyValues(Patient patient, CorePushPatientSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        patient.CoreId = entity.CoreId;
        patient.PersonId = entity.PersonId;
        patient.CurrencyId = entity.CurrencyId;
        patient.IsVip = entity.IsVip;
        patient.FileDate = entity.FileDate;
        patient.ReferralSource = entity.ReferralSource;
        patient.Balance = entity.Balance;
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(patient, entity.UpdatedAt, context);
        else
            CorePushAudit.ClearSoftDelete(patient);
    }

}
