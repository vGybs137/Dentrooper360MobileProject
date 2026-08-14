using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Patients;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPatientRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPatientSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPatientSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        Guid[] patientIds = [.. syncEntities.Select(entity => entity.Id).Distinct()];

        Guid[] personIds = [.. syncEntities
            .Where(entity => entity.Operation != SyncEntityOperation.Deleted)
            .Select(entity => entity.PersonId)
            .Distinct()];

        string[] currencyIds = [.. syncEntities
            .Where(entity => entity.CurrencyId is not null)
            .Select(entity => entity.CurrencyId!)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        var patientsById = await _db.Patients
            .Where(patient =>
                patient.CustomerId == context.CustomerId &&
                patientIds.Contains(patient.Id))
            .ToDictionaryAsync(patient => patient.Id, cancellationToken);

        HashSet<Guid> validPersonIds = personIds.Length == 0
            ? []
            : (await _db.Persons
                .Where(person =>
                    person.CustomerId == context.CustomerId &&
                    person.DeletedAt == null &&
                    personIds.Contains(person.Id))
                .Select(person => person.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet();

        HashSet<string> validCurrencyIds = currencyIds.Length == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _db.Currencies
                .Where(currency =>
                    currency.CustomerId == context.CustomerId &&
                    currency.DeletedAt == null &&
                    currencyIds.Contains(currency.Id))
                .Select(currency => currency.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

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

                if (entity.CurrencyId is not null && !validCurrencyIds.Contains(entity.CurrencyId))
                {
                    context.Results.AddWarning(new ResponseError
                    {
                        Code = "CORE_PUSH_PATIENT_CURRENCY_NOT_FOUND",
                        Message = $"Patient with mobile_id '{entity.Id}' references currency_id '{entity.CurrencyId}' that does not exist, so currency_id was left empty."
                    });
                    entity.CurrencyId = null;
                }
            }

            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, patientsById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, patientsById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, patientsById);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushPatientSyncEntity entity, Dictionary<Guid, Patient> patientsById)
    {
        if (patientsById.TryGetValue(entity.Id, out var existingPatient))
        {
            ApplyValues(existingPatient, entity, context, isUpdate: true);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Patient create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
            return;
        }

        Patient patient = Create(context, entity);
        context.Results.AddCreated();
        _db.Add(patient);
        patientsById.Add(entity.Id, patient);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushPatientSyncEntity entity, Dictionary<Guid, Patient> patientsById)
    {
        if (!patientsById.TryGetValue(entity.Id, out var existingPatient))
        {
            Patient patient = Create(context, entity);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Patient update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
            _db.Add(patient);
            patientsById.Add(entity.Id, patient);
            return;
        }

        ApplyValues(existingPatient, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushPatientSyncEntity entity, Dictionary<Guid, Patient> patientsById)
    {
        if (!patientsById.TryGetValue(entity.Id, out var patient))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Patient delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        patient.DeletedAt = context.SyncTimestamp;
        patient.DeletedByProviderId = SyncServerScope.ServerId;
        context.Results.AddDeleted();
    }

    private static Patient Create(CorePushSyncContext context, CorePushPatientSyncEntity entity)
    {
        Patient patient = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = context.SyncTimestamp,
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
        patient.VipStatusDate = entity.VipStatusDate;
        patient.Balance = entity.Balance;
        patient.DeletedAt = null;
        patient.DeletedByProviderId = null;

        if (isUpdate)
        {
            patient.UpdatedAt = context.SyncTimestamp;
            patient.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }

}
