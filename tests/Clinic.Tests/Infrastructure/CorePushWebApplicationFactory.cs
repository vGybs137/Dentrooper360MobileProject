using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Core.Push.Abstraction;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public sealed class CorePushWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"core-push-tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Trusted_Connection=True;",
                ["Jwt:Secret"] = "test-jwt-secret-at-least-32-characters-long",
                ["Jwt:Issuer"] = "Clinic.Api",
                ["Jwt:Audience"] = "Clinic.Mobile",
                ["Jwt:AccessTokenLifetimeMinutes"] = "10",
                ["Jwt:RefreshTokenLifetimeDays"] = "7"
            });
        });

        builder.ConfigureServices(services =>
        {
            RemoveService(services, descriptor =>
                descriptor.ServiceType == typeof(ClinicDbContext) ||
                descriptor.ServiceType == typeof(DbContextOptions) ||
                descriptor.ServiceType == typeof(DbContextOptions<ClinicDbContext>) ||
                (descriptor.ServiceType.IsGenericType &&
                 descriptor.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>)) ||
                descriptor.ServiceType.FullName?.Contains("ClinicDbContext", StringComparison.Ordinal) == true ||
                descriptor.ImplementationType?.FullName?.Contains("ClinicDbContext", StringComparison.Ordinal) == true);

            services.AddDbContext<ClinicDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            RemoveService(services, descriptor => descriptor.ServiceType == typeof(ICorePushSyncUnitOfWork));
            services.AddScoped<ICorePushSyncUnitOfWork, ImmediateCorePushSyncUnitOfWork>();
        });
    }

    public HttpClient CreateClientAndEnsureDatabase()
    {
        var client = CreateClient();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.Database.EnsureCreated();

        return client;
    }

    private static void RemoveService(IServiceCollection services, Func<ServiceDescriptor, bool> predicate)
    {
        foreach (var descriptor in services.Where(predicate).ToList())
            services.Remove(descriptor);
    }
}
