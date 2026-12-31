using System.Text.Json;
using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Pull.Context;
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
            if (!CorePullPayloadMapper.HasTrustedAttribution(item))
                continue;

            CorePushPersonPayload? frozen = CorePullPayloadMapper.TryDeserialize<CorePushPersonPayload>(item.ClaimedPayload);
            if (frozen is not null)
            {
                rows.Add((item.Operation, frozen));
                continue;
            }

            if (!Guid.TryParse(item.EntityId, out Guid entityId) ||
                !people.TryGetValue(entityId, out Person? person))
                continue;

            rows.Add((item.Operation, CorePullPayloadMapper.MapPerson(person, item)));
        }

        return rows;
    }
}
