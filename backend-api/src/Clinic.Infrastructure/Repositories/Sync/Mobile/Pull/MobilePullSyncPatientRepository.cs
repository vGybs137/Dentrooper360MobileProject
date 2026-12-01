using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Records;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncPatientRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullPatientRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPatientRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Patient> rows = await ApplyPatientPage(
                QueryPatients()
                    .Where(patient =>
                        patient.CustomerId == context.CustomerId &&
                        (patient.LastModifiedAt > context.LastPulledSince ||
                         patient.Person.LastModifiedAt > context.LastPulledSince)),
                context)
            .ToListAsync(cancellationToken);
        NotePatientPage(context, rows);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullPatientRecord>> changes = new(rows.Count);

        foreach (Patient patient in rows)
        {
            SyncEntityOperation operation = Classify(patient, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullPatientRecord>(
                    operation,
                    null,
                    patient.Id.ToString()));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullPatientRecord>(
                operation,
                Map(patient, context.IncludeProfilePhotos),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPatientRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Patient> rows = await ApplyPatientPage(
                QueryPatients().Where(patient => patient.CustomerId == context.CustomerId),
                context)
            .ToListAsync(cancellationToken);
        NotePatientPage(context, rows);

        return BuildFullSyncChanges(rows, context.IncludeProfilePhotos);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPatientRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        List<Patient> rows = await ApplyPatientPage(
                QueryPatients()
                    .Where(patient =>
                        patient.CustomerId == context.CustomerId &&
                        patient.DeletedAt == null &&
                        patient.Person.DeletedAt == null),
                context)
            .ToListAsync(cancellationToken);
        NotePatientPage(context, rows);

        List<MobilePullTableChange<MobilePullPatientRecord>> changes = [];

        foreach (Patient patient in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(patient, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullPatientRecord>(
                SyncEntityOperation.Updated,
                Map(patient, context.IncludeProfilePhotos),
                null));
        }

        return changes;
    }

    private IQueryable<Patient> QueryPatients() =>
        _db.Patients
            .AsNoTracking()
            .Include(patient => patient.Currency)
            .Include(patient => patient.Person)
                .ThenInclude(person => person.Gender)
            .Include(patient => patient.Person)
                .ThenInclude(person => person.BloodType)
            .Include(patient => patient.Person)
                .ThenInclude(person => person.Title);

    private IQueryable<Patient> ApplyPatientPage(IQueryable<Patient> query, MobilePullSyncContext context)
    {
        if (context.PageSize is not int pageSize || pageSize <= 0)
            return query;

        query = query.OrderBy(patient => patient.Id);
        if (context.PatientAfterId is Guid afterId)
            query = query.Where(patient => patient.Id.CompareTo(afterId) > 0);

        return query.Take(pageSize);
    }

    private static void NotePatientPage(MobilePullSyncContext context, IReadOnlyList<Patient> rows)
    {
        if (context.PageSize is not int pageSize || pageSize <= 0 || rows.Count < pageSize)
            return;

        context.HasMore = true;
        context.NextPatientId = rows[^1].Id;
    }

    private static List<MobilePullTableChange<MobilePullPatientRecord>> BuildFullSyncChanges(
        IReadOnlyList<Patient> rows,
        bool includeProfilePhotos)
    {
        List<MobilePullTableChange<MobilePullPatientRecord>> changes = new(rows.Count);

        foreach (Patient patient in rows)
        {
            if (patient.DeletedAt is not null || patient.Person.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullPatientRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    patient.Id.ToString()));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullPatientRecord>(
                SyncEntityOperation.Updated,
                Map(patient, includeProfilePhotos),
                null));
        }

        return changes;
    }

    private static SyncEntityOperation Classify(Patient patient, DateTimeOffset lastPulledSince)
    {
        if (patient.DeletedAt is not null || patient.Person.DeletedAt is not null)
            return SyncEntityOperation.Deleted;

        if (patient.CreatedAt > lastPulledSince && lastPulledSince <= TimeHelper.UnixEpoch)
            return SyncEntityOperation.Created;

        return SyncEntityOperation.Updated;
    }

    private static MobilePullPatientRecord Map(Patient patient, bool includeProfilePhotos)
    {
        Person person = patient.Person;

        return new MobilePullPatientRecord
        {
            Id = patient.Id,
            Currency = patient.Currency?.Symbol,
            IsVip = patient.IsVip,
            FileDate = patient.FileDate,
            ReferralSource = patient.ReferralSource,
            Balance = patient.Balance,
            Gender = person.Gender?.NameEn,
            BloodType = person.BloodType?.Name,
            Title = person.Title?.NameEn,
            FirstName = person.FirstName,
            FatherName = person.FatherName,
            LastName = person.LastName,
            BirthDate = person.BirthDate,
            Address = person.Address,
            CountryCode = person.CountryCode,
            PhoneNumber = person.PhoneNumber,
            EmailAddress = person.EmailAddress,
            IsActive = person.IsActive,
            ProfilePhoto = includeProfilePhotos ? EncodeProfilePhoto(person.ProfilePhoto) : null
        };
    }

    private static string? EncodeProfilePhoto(byte[]? profilePhoto)
    {
        if (profilePhoto is null || profilePhoto.Length == 0)
            return null;

        return Convert.ToBase64String(profilePhoto);
    }
}
