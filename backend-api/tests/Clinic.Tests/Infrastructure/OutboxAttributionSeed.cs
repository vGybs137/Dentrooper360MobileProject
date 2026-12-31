using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

internal static class OutboxAttributionSeed
{
    public static (Guid OperatorId, string OperatorCoreId, Guid SessionId) Ensure(
        IServiceProvider services,
        Guid customerId)
    {
        AuthTestUser user = AuthTestSeed.EnsureProvider(services, customerId);
        using IServiceScope scope = services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = db.Operators.Single(item =>
            item.CustomerId == customerId &&
            item.Id == user.OperatorId);

        return (operatorAccount.Id, operatorAccount.CoreId, Guid.NewGuid());
    }
}
