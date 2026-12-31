using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public static class CorePullAckSeed
{
    public static List<Guid> SeedPendingPersons(
        IServiceProvider services,
        Guid customerId,
        int count,
        string firstNamePrefix = "Perf")
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        (Guid operatorId, string operatorCoreId, Guid sessionId) = OutboxAttributionSeed.Ensure(services, customerId);
        List<Guid> ids = new(count);
        DateTimeOffset now = DateTimeOffset.UtcNow;

        for (int index = 0; index < count; index++)
        {
            Guid personId = Guid.NewGuid();
            ids.Add(personId);

            db.Persons.Add(new Person
            {
                Id = personId,
                CustomerId = customerId,
                FirstName = $"{firstNamePrefix}{index}",
                IsActive = true,
                CreatedAt = SyncServerScope.ServerCreatedAt,
                LastSyncedAt = SyncServerScope.ServerCreatedAt
            });

            db.MobileSyncOutbox.Add(new MobileSyncOutbox
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId,
                EntityType = SyncEntityType.Person,
                EntityId = personId.ToString(),
                Operation = SyncEntityOperation.Created,
                Status = SyncOperationStatus.Pending,
                CreatedAt = now.AddMilliseconds(index),
                OperatorId = operatorId,
                OperatorCoreId = operatorCoreId,
                OperatorSessionId = sessionId
            });
        }

        db.SaveChanges();
        return ids;
    }
}
