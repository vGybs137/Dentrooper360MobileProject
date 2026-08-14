using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Repositories.Sync.Core.Push;
using Clinic.Sync.Core.Push.Abstraction;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:DefaultConnection' is not configured.");

        services.AddDbContext<ClinicDbContext>((_, options) =>
        {
            options.UseSqlServer(
                connectionString,
                sqlOptions => sqlOptions.EnableRetryOnFailure()
            );
        });

        services.AddScoped<ICorePushSyncUnitOfWork, CorePushSyncUnitOfWork>();

        return services;
    }
}
