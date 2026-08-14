using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Helpers;
using Clinic.Sync.Core.Push.Tables.Persons;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPersonRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPersonSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        Guid[] personIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.Id));
        var personsById = await CorePushLookups.LoadByGuidId(
            _db.Persons,
            context.CustomerId,
            personIds,
            cancellationToken);

        string[] genderIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.GenderId));
        string[] bloodTypeIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.BloodTypeId));
        string[] titleIds = CorePushLookups.DistinctIds(syncEntities.Select(entity => entity.TitleId));

        HashSet<string> validGenderIds = await CorePushLookups.LoadValidStringIds(
            _db.Genders,
            context.CustomerId,
            genderIds,
            cancellationToken);
        HashSet<string> validBloodTypeIds = await CorePushLookups.LoadValidStringIds(
            _db.BloodTypes,
            context.CustomerId,
            bloodTypeIds,
            cancellationToken);
        HashSet<string> validTitleIds = await CorePushLookups.LoadValidStringIds(
            _db.Titles,
            context.CustomerId,
            titleIds,
            cancellationToken);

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
            CorePushUpsertResults.AlreadyExists(context, "Person", entity.Id);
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
            CorePushUpsertResults.DoesNotExistCreated(context, "Person", entity.Id);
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
            CorePushUpsertResults.DoesNotExistSkipped(context, "Person", entity.Id);
            return;
        }

        CorePushAudit.StampDelete(person, context.SyncTimestamp);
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
        if (isUpdate)
            CorePushAudit.RestoreAndStampUpdate(person, context.SyncTimestamp);
        else
            CorePushAudit.ClearSoftDelete(person);
    }

    private static void ClearMissingOptionalLookups(
        CorePushSyncContext context,
        CorePushPersonSyncEntity entity,
        HashSet<string> validGenderIds,
        HashSet<string> validBloodTypeIds,
        HashSet<string> validTitleIds)
    {
        entity.GenderId = CorePushLookups.ClearMissingOptional(
            context,
            entity.GenderId,
            validGenderIds,
            "CORE_PUSH_PERSON_GENDER_NOT_FOUND",
            $"Person with mobile_id '{entity.Id}' references gender_id '{entity.GenderId}' that does not exist, so gender_id was left empty.");

        entity.BloodTypeId = CorePushLookups.ClearMissingOptional(
            context,
            entity.BloodTypeId,
            validBloodTypeIds,
            "CORE_PUSH_PERSON_BLOOD_TYPE_NOT_FOUND",
            $"Person with mobile_id '{entity.Id}' references blood_type_id '{entity.BloodTypeId}' that does not exist, so blood_type_id was left empty.");

        entity.TitleId = CorePushLookups.ClearMissingOptional(
            context,
            entity.TitleId,
            validTitleIds,
            "CORE_PUSH_PERSON_TITLE_NOT_FOUND",
            $"Person with mobile_id '{entity.Id}' references title_id '{entity.TitleId}' that does not exist, so title_id was left empty.");
    }
}
