using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Application.Normalization;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Push.Helpers;
using Clinic.Sync.Common;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Helpers;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Push;

public sealed class MobilePushSyncPatientRepository(ClinicDbContext db)
    : IMobilePushSyncTableRepository<MobilePushPatientRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<MobilePushPatientRecord>> changes,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
            return;

        Guid[] ids = CollectIds(changes);
        Dictionary<Guid, Patient> patientsById = await _db.Patients
            .Include(patient => patient.Person)
            .Where(patient => patient.CustomerId == context.CustomerId && ids.Contains(patient.Id))
            .ToDictionaryAsync(patient => patient.Id, cancellationToken);

        IReadOnlyDictionary<string, string> currenciesBySymbol = await MobilePushLookupResolver.LoadCurrencyIdsBySymbol(
            _db,
            context.CustomerId,
            cancellationToken);
        IReadOnlyDictionary<string, string> gendersByName = await MobilePushLookupResolver.LoadGenderIdsByNameEn(
            _db,
            context.CustomerId,
            cancellationToken);
        IReadOnlyDictionary<string, string> bloodTypesByName = await MobilePushLookupResolver.LoadBloodTypeIdsByName(
            _db,
            context.CustomerId,
            cancellationToken);
        IReadOnlyDictionary<string, string> titlesByName = await MobilePushLookupResolver.LoadTitleIdsByNameEn(
            _db,
            context.CustomerId,
            cancellationToken);

        foreach (MobilePushTableChange<MobilePushPatientRecord> change in changes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (change.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyCreated(context, change.Record!, patientsById, currenciesBySymbol, gendersByName, bloodTypesByName, titlesByName);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdated(context, change.Record!, patientsById, currenciesBySymbol, gendersByName, bloodTypesByName, titlesByName);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDeleted(context, change.DeletedId!, patientsById);
                    break;
            }
        }
    }

    private static Guid[] CollectIds(IReadOnlyList<MobilePushTableChange<MobilePushPatientRecord>> changes)
    {
        HashSet<Guid> ids = [];

        foreach (MobilePushTableChange<MobilePushPatientRecord> change in changes)
        {
            if (change.Operation == SyncEntityOperation.Deleted)
            {
                if (Guid.TryParse(change.DeletedId, out Guid deletedId))
                    ids.Add(deletedId);
                continue;
            }

            ids.Add(change.Record!.Id);
        }

        return [.. ids];
    }

    private void ApplyCreated(
        MobilePushSyncContext context,
        MobilePushPatientRecord record,
        Dictionary<Guid, Patient> patientsById,
        IReadOnlyDictionary<string, string> currenciesBySymbol,
        IReadOnlyDictionary<string, string> gendersByName,
        IReadOnlyDictionary<string, string> bloodTypesByName,
        IReadOnlyDictionary<string, string> titlesByName)
    {
        if (patientsById.TryGetValue(record.Id, out Patient? existing))
        {
            EnsureNotConflicted(existing, context);
            ApplyValues(existing, existing.Person, record, currenciesBySymbol, gendersByName, bloodTypesByName, titlesByName);
            StampUpdate(existing, context);
            RecordOutbox(context, existing, SyncEntityOperation.Updated);
            return;
        }

        Person person = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = context.CustomerId,
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        Patient created = new()
        {
            Id = record.Id,
            CustomerId = context.CustomerId,
            PersonId = person.Id,
            CreatedByProviderId = MobilePushAudit.ResolveActorProviderId(context)
        };

        ApplyValues(created, person, record, currenciesBySymbol, gendersByName, bloodTypesByName, titlesByName);
        MobilePushAudit.StampCreate(person, context);
        MobilePushAudit.StampCreate(created, context);
        patientsById[created.Id] = created;
        _db.Persons.Add(person);
        _db.Patients.Add(created);
        RecordOutbox(context, created, SyncEntityOperation.Created);
    }

    private void ApplyUpdated(
        MobilePushSyncContext context,
        MobilePushPatientRecord record,
        Dictionary<Guid, Patient> patientsById,
        IReadOnlyDictionary<string, string> currenciesBySymbol,
        IReadOnlyDictionary<string, string> gendersByName,
        IReadOnlyDictionary<string, string> bloodTypesByName,
        IReadOnlyDictionary<string, string> titlesByName)
    {
        if (!patientsById.TryGetValue(record.Id, out Patient? existing))
        {
            ApplyCreated(context, record, patientsById, currenciesBySymbol, gendersByName, bloodTypesByName, titlesByName);
            return;
        }

        if (existing.DeletedAt is not null || existing.Person.DeletedAt is not null)
            throw new MobilePushConflictException(SyncTableNames.Patients, record.Id.ToString());

        EnsureNotConflicted(existing, context);
        ApplyValues(existing, existing.Person, record, currenciesBySymbol, gendersByName, bloodTypesByName, titlesByName);
        StampUpdate(existing, context);
        RecordOutbox(context, existing, SyncEntityOperation.Updated);
    }

    private void ApplyDeleted(
        MobilePushSyncContext context,
        string id,
        Dictionary<Guid, Patient> patientsById)
    {
        if (!Guid.TryParse(id, out Guid patientId))
            return;

        if (!patientsById.TryGetValue(patientId, out Patient? existing))
            return;

        if (existing.DeletedAt is not null && existing.Person.DeletedAt is not null)
            return;

        EnsureNotConflicted(existing, context);
        MobilePushAudit.StampDelete(existing.Person, context);
        MobilePushAudit.StampDelete(existing, context);
        RecordOutbox(context, existing, SyncEntityOperation.Deleted);
    }

    private static void EnsureNotConflicted(Patient patient, MobilePushSyncContext context)
    {
        string id = patient.Id.ToString();
        MobilePushConflictHelper.EnsureNotConflicted(patient, context, SyncTableNames.Patients, id);
        MobilePushConflictHelper.EnsureNotConflicted(patient.Person, context, SyncTableNames.Patients, id);
    }

    private static void StampUpdate(Patient patient, MobilePushSyncContext context)
    {
        MobilePushAudit.StampUpdate(patient.Person, context);
        MobilePushAudit.StampUpdate(patient, context);
    }

    private static void RecordOutbox(
        MobilePushSyncContext context,
        Patient patient,
        SyncEntityOperation operation)
    {
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Patient, patient.Id, operation);
        MobilePushOutboxRecorder.Record(context, SyncEntityType.Person, patient.PersonId, operation);
    }

    private static void ApplyValues(
        Patient patient,
        Person person,
        MobilePushPatientRecord record,
        IReadOnlyDictionary<string, string> currenciesBySymbol,
        IReadOnlyDictionary<string, string> gendersByName,
        IReadOnlyDictionary<string, string> bloodTypesByName,
        IReadOnlyDictionary<string, string> titlesByName)
    {
        patient.CurrencyId = MobilePushLookupResolver.ResolveId(currenciesBySymbol, record.Currency);
        patient.IsVip = record.IsVip;
        patient.FileDate = record.FileDate;
        patient.ReferralSource = StringNormalizer.NormalizeOptional(record.ReferralSource);
        patient.Balance = record.Balance;

        person.GenderId = MobilePushLookupResolver.ResolveId(gendersByName, record.Gender);
        person.BloodTypeId = MobilePushLookupResolver.ResolveId(bloodTypesByName, record.BloodType);
        person.TitleId = MobilePushLookupResolver.ResolveId(titlesByName, record.Title);
        person.FirstName = StringNormalizer.CapitalizeOptional(record.FirstName);
        person.FatherName = StringNormalizer.CapitalizeOptional(record.FatherName);
        person.LastName = StringNormalizer.CapitalizeOptional(record.LastName);
        person.BirthDate = record.BirthDate;
        person.Address = StringNormalizer.CapitalizeOptional(record.Address);
        person.CountryCode = record.CountryCode;
        person.PhoneNumber = record.PhoneNumber;
        person.EmailAddress = record.EmailAddress;
        person.IsActive = record.IsActive;
        person.ProfilePhoto = DecodeProfilePhoto(record.ProfilePhoto);
    }

    private static byte[]? DecodeProfilePhoto(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (ProfilePhotoLimit.ExceedsEncodedLimit(value))
            throw new InvalidOperationException("Photo exceeds the 4 MB encoded limit.");

        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
