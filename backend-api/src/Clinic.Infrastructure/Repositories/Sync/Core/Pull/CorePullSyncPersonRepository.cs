using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Tables.Persons;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Pull;

public sealed class CorePullSyncPersonRepository(ClinicDbContext db)
    : ICorePullSyncTableRepository<CorePushPersonPayload>
{
    private readonly ClinicDbContext _db = db;

    public SyncEntityType EntityType => SyncEntityType.Person;

    public async Task<IReadOnlyList<(SyncEntityOperation Operation, CorePushPersonPayload Payload)>> LoadAsync(
        CorePullSyncContext context,
        CancellationToken cancellationToken)
    {
        Guid[] ids = [.. context.OutboxItems
            .Where(item => item.EntityType == EntityType)
            .Select(item => Guid.TryParse(item.EntityId, out Guid id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)];

        if (ids.Length == 0)
            return [];

        Dictionary<Guid, Person> people = await _db.Persons
            .AsNoTracking()
            .Where(person => person.CustomerId == context.CustomerId && ids.Contains(person.Id))
            .ToDictionaryAsync(person => person.Id, cancellationToken);

        List<(SyncEntityOperation, CorePushPersonPayload)> rows = [];

        foreach (var item in context.OutboxItems.Where(item => item.EntityType == EntityType))
        {
            if (!HasTrustedAttribution(item) ||
                !Guid.TryParse(item.EntityId, out Guid entityId) ||
                !people.TryGetValue(entityId, out Person? person))
                continue;

            rows.Add((item.Operation, Map(person, item)));
        }

        return rows;
    }

    private static CorePushPersonPayload Map(Person person, CorePullOutboxItem item)
    {
        return new CorePushPersonPayload
        {
            MobileId = person.Id.ToString(),
            CoreId = person.CoreId,
            CreatedAt = person.CreatedAt,
            UpdatedAt = person.UpdatedAt,
            DeletedAt = person.DeletedAt,
            GenderId = OptionalCoreId(person.GenderId),
            BloodTypeId = OptionalCoreId(person.BloodTypeId),
            TitleId = OptionalCoreId(person.TitleId),
            FirstName = person.FirstName,
            FatherName = person.FatherName,
            LastName = person.LastName,
            BirthDate = person.BirthDate,
            Address = person.Address,
            CountryCode = person.CountryCode,
            PhoneNumber = person.PhoneNumber,
            EmailAddress = person.EmailAddress,
            IsActive = person.IsActive,
            ProfilePhoto = person.ProfilePhoto is { Length: > 0 }
                ? Convert.ToBase64String(person.ProfilePhoto)
                : null,
            OperatorId = item.OperatorId?.ToString("D"),
            OperatorCoreId = item.OperatorCoreId,
            OperatorSessionId = item.OperatorSessionId?.ToString("D"),
            BranchId = item.BranchId?.ToString("D")
        };
    }

    private static bool HasTrustedAttribution(CorePullOutboxItem item) =>
        item.OperatorId is not null &&
        item.OperatorSessionId is not null &&
        !string.IsNullOrWhiteSpace(item.OperatorCoreId) &&
        item.OperatorCoreId != "-1";

    private static string? OptionalCoreId(string? id)
    {
        return CoreSyncIdHelper.TryGetCoreId(id ?? string.Empty, out string coreId) ? coreId : null;
    }
}
