using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Persons;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPersonRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPersonSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        Guid[] personIds = [.. syncEntities.Select(entity => entity.Id).Distinct()];

        var personsById = await _db.Persons
            .Where(person =>
                person.CustomerId == context.CustomerId &&
                personIds.Contains(person.Id))
            .ToDictionaryAsync(person => person.Id, cancellationToken);

        string[] genderIds = DistinctIds(syncEntities.Select(entity => entity.GenderId));
        string[] bloodTypeIds = DistinctIds(syncEntities.Select(entity => entity.BloodTypeId));
        string[] titleIds = DistinctIds(syncEntities.Select(entity => entity.TitleId));

        HashSet<string> validGenderIds = genderIds.Length == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _db.Genders
                .Where(gender =>
                    gender.CustomerId == context.CustomerId &&
                    gender.DeletedAt == null &&
                    genderIds.Contains(gender.Id))
                .Select(gender => gender.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        HashSet<string> validBloodTypeIds = bloodTypeIds.Length == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _db.BloodTypes
                .Where(bloodType =>
                    bloodType.CustomerId == context.CustomerId &&
                    bloodType.DeletedAt == null &&
                    bloodTypeIds.Contains(bloodType.Id))
                .Select(bloodType => bloodType.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        HashSet<string> validTitleIds = titleIds.Length == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _db.Titles
                .Where(title =>
                    title.CustomerId == context.CustomerId &&
                    title.DeletedAt == null &&
                    titleIds.Contains(title.Id))
                .Select(title => title.Id)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (CorePushPersonSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                ClearMissingOptionalLookups(context, entity, validGenderIds, validBloodTypeIds, validTitleIds);
            }

            switch (entity.Operation)
            {
                case SyncEntityOperation.Created:
                    ApplyInsert(context, entity, personsById);
                    break;
                case SyncEntityOperation.Updated:
                    ApplyUpdate(context, entity, personsById);
                    break;
                case SyncEntityOperation.Deleted:
                    ApplyDelete(context, entity, personsById);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private void ApplyInsert(CorePushSyncContext context, CorePushPersonSyncEntity entity, Dictionary<Guid, Person> personsById)
    {
        if (personsById.TryGetValue(entity.Id, out var existingPerson))
        {
            ApplyValues(existingPerson, entity, context, isUpdate: true);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_ALREADY_EXISTS",
                Message = $"Person create record with id {entity.Id} already exists, so it was updated."
            });
            context.Results.AddUpdated();
            return;
        }

        Person person = Create(context, entity);
        context.Results.AddCreated();
        _db.Add(person);
        personsById.Add(entity.Id, person);
    }

    private void ApplyUpdate(CorePushSyncContext context, CorePushPersonSyncEntity entity, Dictionary<Guid, Person> personsById)
    {
        if (!personsById.TryGetValue(entity.Id, out var existingPerson))
        {
            Person person = Create(context, entity);
            context.Results.AddWarning(new ResponseError
            {
                Code = "UPDATE_RECORD_DOES_NOT_EXISTS",
                Message = $"Person update record with id {entity.Id} does not exist, so it was created."
            });
            context.Results.AddCreated();
            _db.Add(person);
            personsById.Add(entity.Id, person);
            return;
        }

        ApplyValues(existingPerson, entity, context, isUpdate: true);
        context.Results.AddUpdated();
    }

    private static void ApplyDelete(CorePushSyncContext context, CorePushPersonSyncEntity entity, Dictionary<Guid, Person> personsById)
    {
        if (!personsById.TryGetValue(entity.Id, out var person))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "DELETE_RECORD_DOES_NOT_EXISTS",
                Message = $"Person delete record with id {entity.Id} does not exist, so it was skipped."
            });
            return;
        }

        person.DeletedAt = context.SyncTimestamp;
        person.DeletedByProviderId = SyncServerScope.ServerId;
        context.Results.AddDeleted();
    }

    private static Person Create(CorePushSyncContext context, CorePushPersonSyncEntity entity)
    {
        Person person = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = context.SyncTimestamp,
            CreatedByProviderId = SyncServerScope.ServerId
        };

        ApplyValues(person, entity, context, isUpdate: false);
        return person;
    }

    private static void ApplyValues(Person person, CorePushPersonSyncEntity entity, CorePushSyncContext context, bool isUpdate)
    {
        person.CoreId = entity.CoreId;
        person.GenderId = entity.GenderId;
        person.BloodTypeId = entity.BloodTypeId;
        person.TitleId = entity.TitleId;
        person.FirstName = entity.FirstName;
        person.FatherName = entity.FatherName;
        person.LastName = entity.LastName;
        person.BirthDate = entity.BirthDate;
        person.Address = entity.Address;
        person.CountryCode = entity.CountryCode;
        person.PhoneNumber = entity.PhoneNumber;
        person.EmailAddress = entity.EmailAddress;
        person.IsActive = entity.IsActive;
        person.ProfilePhoto = entity.ProfilePhoto;
        person.DeletedAt = null;
        person.DeletedByProviderId = null;

        if (isUpdate)
        {
            person.UpdatedAt = context.SyncTimestamp;
            person.UpdatedByProviderId = SyncServerScope.ServerId;
        }
    }

    private static void ClearMissingOptionalLookups(
        CorePushSyncContext context,
        CorePushPersonSyncEntity entity,
        HashSet<string> validGenderIds,
        HashSet<string> validBloodTypeIds,
        HashSet<string> validTitleIds)
    {
        if (entity.GenderId is not null && !validGenderIds.Contains(entity.GenderId))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "CORE_PUSH_PERSON_GENDER_NOT_FOUND",
                Message = $"Person with mobile_id '{entity.Id}' references gender_id '{entity.GenderId}' that does not exist, so gender_id was left empty."
            });
            entity.GenderId = null;
        }

        if (entity.BloodTypeId is not null && !validBloodTypeIds.Contains(entity.BloodTypeId))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "CORE_PUSH_PERSON_BLOOD_TYPE_NOT_FOUND",
                Message = $"Person with mobile_id '{entity.Id}' references blood_type_id '{entity.BloodTypeId}' that does not exist, so blood_type_id was left empty."
            });
            entity.BloodTypeId = null;
        }

        if (entity.TitleId is not null && !validTitleIds.Contains(entity.TitleId))
        {
            context.Results.AddWarning(new ResponseError
            {
                Code = "CORE_PUSH_PERSON_TITLE_NOT_FOUND",
                Message = $"Person with mobile_id '{entity.Id}' references title_id '{entity.TitleId}' that does not exist, so title_id was left empty."
            });
            entity.TitleId = null;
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
