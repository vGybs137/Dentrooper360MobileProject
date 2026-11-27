using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Clinic.Infrastructure.Repositories.Sync.Core.Push.Helpers;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Tables.Persons;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncPersonRepository(ClinicDbContext db) : ICorePushSyncTableRepository<CorePushPersonSyncEntity>
{
    private readonly ClinicDbContext _db = db;

    public async Task ApplyAsync(CorePushSyncContext context, List<CorePushPersonSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        if (context.PreferBulkPersist)
        {
            await ApplyBulkAsync(context, syncEntities, cancellationToken);
            return;
        }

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
            SyncServerScope.ServerCustomerId,
            genderIds,
            cancellationToken);
        HashSet<string> validBloodTypeIds = await CorePushLookups.LoadValidStringIds(
            _db.BloodTypes,
            SyncServerScope.ServerCustomerId,
            bloodTypeIds,
            cancellationToken);
        HashSet<string> validTitleIds = await CorePushLookups.LoadValidStringIds(
            _db.Titles,
            SyncServerScope.ServerCustomerId,
            titleIds,
            cancellationToken);

        foreach (CorePushPersonSyncEntity entity in syncEntities)
        {
            if (entity.Operation != SyncEntityOperation.Deleted)
            {
                ClearMissingOptionalLookups(context, entity, validGenderIds, validBloodTypeIds, validTitleIds);
            }

            CorePushGuidKeyUpsert.Apply(
                context,
                entity.Operation,
                entity.Id,
                personsById,
                () => Create(context, entity),
                existing => ApplyValues(existing, entity, context, isUpdate: true),
                existing => CorePushAudit.StampDelete(existing, entity.DeletedAt, context),
                person => _db.Add(person),
                "Person");
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyBulkAsync(
        CorePushSyncContext context,
        List<CorePushPersonSyncEntity> syncEntities,
        CancellationToken cancellationToken)
    {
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
            SyncServerScope.ServerCustomerId,
            genderIds,
            cancellationToken);
        HashSet<string> validBloodTypeIds = await CorePushLookups.LoadValidStringIds(
            _db.BloodTypes,
            SyncServerScope.ServerCustomerId,
            bloodTypeIds,
            cancellationToken);
        HashSet<string> validTitleIds = await CorePushLookups.LoadValidStringIds(
            _db.Titles,
            SyncServerScope.ServerCustomerId,
            titleIds,
            cancellationToken);

        bool useSqlBulk = CoreFirstSyncBulkWriter.CanUseSqlBulkCopy(_db);
        List<Person> rows = new(syncEntities.Count);

        foreach (CorePushPersonSyncEntity entity in syncEntities)
        {
            if (entity.Operation == SyncEntityOperation.Deleted)
                continue;

            ClearMissingOptionalLookups(context, entity, validGenderIds, validBloodTypeIds, validTitleIds);

            if (personsById.TryGetValue(entity.Id, out Person? existing))
            {
                ApplyValues(existing, entity, context, isUpdate: true);
                rows.Add(existing);
                context.Results.AddUpdated();
                continue;
            }

            Person created = Create(context, entity);
            CorePushAudit.ClearSoftDelete(created);
            CorePushAudit.StampCreate(created, context);
            rows.Add(created);
            personsById[entity.Id] = created;
            context.Results.AddCreated();

            if (!useSqlBulk)
                _db.Add(created);
        }

        await CoreFirstSyncBulkWriter.PersistAsync(
            _db,
            "persons",
            CoreFirstSyncBulkColumns.Persons,
            rows,
            person =>
            [
                person.Id,
                person.CoreId,
                person.CustomerId,
                person.GenderId,
                person.BloodTypeId,
                person.TitleId,
                person.FirstName,
                person.FatherName,
                person.LastName,
                person.BirthDate,
                person.Address,
                person.CountryCode,
                person.PhoneNumber,
                person.EmailAddress,
                person.IsActive,
                person.ProfilePhoto,
                .. CoreFirstSyncBulkColumns.AuditValues(
                    person.CreatedByProviderId!,
                    person.UpdatedByProviderId,
                    person.DeletedByProviderId,
                    person.CreatedAt,
                    person.UpdatedAt,
                    person.DeletedAt,
                    person.LastSyncedAt,
                    person.LastModifiedAt)
            ],
            cancellationToken);
    }

    private static Person Create(CorePushSyncContext context, CorePushPersonSyncEntity entity)
    {
        Person person = new()
        {
            Id = entity.Id,
            CustomerId = context.CustomerId,
            CreatedAt = entity.CreatedAt ?? context.SyncTimestamp,
            LastSyncedAt = context.SyncTimestamp,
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
            CorePushAudit.RestoreAndStampUpdate(person, entity.UpdatedAt, context);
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
