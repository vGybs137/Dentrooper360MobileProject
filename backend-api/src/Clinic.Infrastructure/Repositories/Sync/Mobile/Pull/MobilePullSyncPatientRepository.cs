using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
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
        List<PatientPullRow> rows = await LoadRowsAsync(
            QueryPatients()
                .Where(patient =>
                    patient.CustomerId == context.CustomerId &&
                    (patient.LastModifiedAt > context.LastPulledSince ||
                     patient.Person.LastModifiedAt > context.LastPulledSince)),
            context,
            cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullPatientRecord>> changes = new(rows.Count);

        foreach (PatientPullRow patient in rows)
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
        List<PatientPullRow> rows = await LoadRowsAsync(
            QueryPatients().Where(patient => patient.CustomerId == context.CustomerId),
            context,
            cancellationToken);

        return BuildFullSyncChanges(rows, context.IncludeProfilePhotos);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPatientRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        List<PatientPullRow> rows = await LoadRowsAsync(
            QueryPatients()
                .Where(patient =>
                    patient.CustomerId == context.CustomerId &&
                    patient.DeletedAt == null &&
                    patient.Person.DeletedAt == null),
            context,
            cancellationToken);

        List<MobilePullTableChange<MobilePullPatientRecord>> changes = [];

        foreach (PatientPullRow patient in rows)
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
        _db.Patients.AsNoTracking();

    private async Task<List<PatientPullRow>> LoadRowsAsync(
        IQueryable<Patient> query,
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<PatientPullRow> rows = await Project(ApplyPatientPage(query, context), context.IncludeProfilePhotos)
            .ToListAsync(cancellationToken);
        NotePatientPage(context, rows);
        return rows;
    }

    private IQueryable<Patient> ApplyPatientPage(IQueryable<Patient> query, MobilePullSyncContext context)
    {
        if (context.PageSize is not int pageSize || pageSize <= 0)
            return query;

        query = query.OrderBy(patient => patient.Id);
        if (context.PatientAfterId is Guid afterId)
            query = query.Where(patient => patient.Id.CompareTo(afterId) > 0);

        return query.Take(pageSize);
    }

    private static IQueryable<PatientPullRow> Project(IQueryable<Patient> query, bool includeProfilePhotos)
    {
        if (!includeProfilePhotos)
        {
            return query.Select(patient => new PatientPullRow
            {
                Id = patient.Id,
                CreatedAt = patient.CreatedAt,
                DeletedAt = patient.DeletedAt,
                PersonDeletedAt = patient.Person.DeletedAt,
                CurrencyId = patient.CurrencyId,
                Currency = patient.Currency != null ? patient.Currency.Symbol : null,
                IsVip = patient.IsVip,
                FileDate = patient.FileDate,
                ReferralSource = patient.ReferralSource,
                Balance = patient.Balance,
                GenderId = patient.Person.GenderId,
                Gender = patient.Person.Gender != null ? patient.Person.Gender.NameEn : null,
                BloodTypeId = patient.Person.BloodTypeId,
                BloodType = patient.Person.BloodType != null ? patient.Person.BloodType.Name : null,
                TitleId = patient.Person.TitleId,
                Title = patient.Person.Title != null ? patient.Person.Title.NameEn : null,
                FirstName = patient.Person.FirstName,
                FatherName = patient.Person.FatherName,
                LastName = patient.Person.LastName,
                BirthDate = patient.Person.BirthDate,
                Address = patient.Person.Address,
                CountryCode = patient.Person.CountryCode,
                PhoneNumber = patient.Person.PhoneNumber,
                EmailAddress = patient.Person.EmailAddress,
                IsActive = patient.Person.IsActive,
                HasProfilePhoto = patient.Person.ProfilePhoto != null && patient.Person.ProfilePhoto.Length > 0,
                ProfilePhoto = null
            });
        }

        return query.Select(patient => new PatientPullRow
        {
            Id = patient.Id,
            CreatedAt = patient.CreatedAt,
            DeletedAt = patient.DeletedAt,
            PersonDeletedAt = patient.Person.DeletedAt,
            CurrencyId = patient.CurrencyId,
            Currency = patient.Currency != null ? patient.Currency.Symbol : null,
            IsVip = patient.IsVip,
            FileDate = patient.FileDate,
            ReferralSource = patient.ReferralSource,
            Balance = patient.Balance,
            GenderId = patient.Person.GenderId,
            Gender = patient.Person.Gender != null ? patient.Person.Gender.NameEn : null,
            BloodTypeId = patient.Person.BloodTypeId,
            BloodType = patient.Person.BloodType != null ? patient.Person.BloodType.Name : null,
            TitleId = patient.Person.TitleId,
            Title = patient.Person.Title != null ? patient.Person.Title.NameEn : null,
            FirstName = patient.Person.FirstName,
            FatherName = patient.Person.FatherName,
            LastName = patient.Person.LastName,
            BirthDate = patient.Person.BirthDate,
            Address = patient.Person.Address,
            CountryCode = patient.Person.CountryCode,
            PhoneNumber = patient.Person.PhoneNumber,
            EmailAddress = patient.Person.EmailAddress,
            IsActive = patient.Person.IsActive,
            HasProfilePhoto = patient.Person.ProfilePhoto != null && patient.Person.ProfilePhoto.Length > 0,
            ProfilePhoto = patient.Person.ProfilePhoto
        });
    }

    private static void NotePatientPage(MobilePullSyncContext context, IReadOnlyList<PatientPullRow> rows)
    {
        if (context.PageSize is not int pageSize || pageSize <= 0 || rows.Count < pageSize)
            return;

        context.HasMore = true;
        context.NextPatientId = rows[^1].Id;
    }

    private static List<MobilePullTableChange<MobilePullPatientRecord>> BuildFullSyncChanges(
        IReadOnlyList<PatientPullRow> rows,
        bool includeProfilePhotos)
    {
        List<MobilePullTableChange<MobilePullPatientRecord>> changes = new(rows.Count);

        foreach (PatientPullRow patient in rows)
        {
            if (patient.DeletedAt is not null || patient.PersonDeletedAt is not null)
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

    private static SyncEntityOperation Classify(PatientPullRow patient, DateTimeOffset lastPulledSince)
    {
        if (patient.DeletedAt is not null || patient.PersonDeletedAt is not null)
            return SyncEntityOperation.Deleted;

        if (patient.CreatedAt > lastPulledSince && lastPulledSince <= TimeHelper.UnixEpoch)
            return SyncEntityOperation.Created;

        return SyncEntityOperation.Updated;
    }

    private static MobilePullPatientRecord Map(PatientPullRow patient, bool includeProfilePhotos)
    {
        return new MobilePullPatientRecord
        {
            Id = patient.Id,
            Currency = patient.Currency,
            IsVip = patient.IsVip,
            FileDate = patient.FileDate,
            ReferralSource = patient.ReferralSource,
            Balance = patient.Balance,
            Gender = patient.Gender,
            BloodType = patient.BloodType,
            Title = patient.Title,
            FirstName = patient.FirstName,
            FatherName = patient.FatherName,
            LastName = patient.LastName,
            BirthDate = patient.BirthDate,
            Address = patient.Address,
            CountryCode = patient.CountryCode,
            PhoneNumber = patient.PhoneNumber,
            EmailAddress = patient.EmailAddress,
            IsActive = patient.IsActive,
            IncludeProfilePhoto = includeProfilePhotos,
            ProfilePhoto = includeProfilePhotos ? EncodeProfilePhoto(patient.ProfilePhoto) : null
        };
    }

    private static string? EncodeProfilePhoto(byte[]? profilePhoto)
    {
        if (profilePhoto is null || profilePhoto.Length == 0)
            return null;

        return Convert.ToBase64String(profilePhoto);
    }
}
