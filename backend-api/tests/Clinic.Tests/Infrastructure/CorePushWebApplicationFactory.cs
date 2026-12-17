using Clinic.Application.Security.Authentication;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public class CorePushWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"core-push-tests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused;Database=unused;Trusted_Connection=True;");
        builder.UseSetting("Jwt:Secret", "test-jwt-secret-at-least-32-characters-long");
        builder.UseSetting("Jwt:Issuer", "Clinic.Api");
        builder.UseSetting("Jwt:Audience", "Clinic.Mobile");
        builder.UseSetting("Jwt:AccessTokenLifetimeMinutes", "10");
        builder.UseSetting("Jwt:CoreAccessTokenLifetimeHours", "6");
        builder.UseSetting("Jwt:RefreshTokenLifetimeDays", "7");
        builder.UseSetting("Crm:BaseUrl", "https://crm.dentrooper.com/");
        builder.UseSetting("Crm:ApiKey", FakeCrmCustomerValidationClient.ApiKey);

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Trusted_Connection=True;",
                ["Jwt:Secret"] = "test-jwt-secret-at-least-32-characters-long",
                ["Jwt:Issuer"] = "Clinic.Api",
                ["Jwt:Audience"] = "Clinic.Mobile",
                ["Jwt:AccessTokenLifetimeMinutes"] = "10",
                ["Jwt:CoreAccessTokenLifetimeHours"] = "6",
                ["Jwt:RefreshTokenLifetimeDays"] = "7",
                ["Crm:BaseUrl"] = "https://crm.dentrooper.com/",
                ["Crm:ApiKey"] = FakeCrmCustomerValidationClient.ApiKey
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

            RemoveService(services, descriptor => descriptor.ServiceType == typeof(ICrmCustomerValidationClient));
            services.AddSingleton<ICrmCustomerValidationClient, FakeCrmCustomerValidationClient>();
        });
    }

    public HttpClient CreateClientAndEnsureDatabase()
    {
        var client = CreateClient();
        CorePushHttp.AttachFactory(client, this);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.Database.EnsureCreated();
        SeedDesktopProviderRole(db);

        return client;
    }

    private static void SeedDesktopProviderRole(ClinicDbContext db)
    {
        string providerRoleId = CoreSyncIdHelper.BuildId(Guid.Empty, "provider");
        if (db.Roles.Any(role => role.Id == providerRoleId))
            return;

        db.Roles.Add(new Role
        {
            Id = providerRoleId,
            Name = "Provider",
            NormalizedName = "CORE_PROVIDER",
            SyncScope = MobileSyncScope.ProviderPanel
        });
        db.SaveChanges();
    }

    private static void RemoveService(IServiceCollection services, Func<ServiceDescriptor, bool> predicate)
    {
        foreach (var descriptor in services.Where(predicate).ToList())
            services.Remove(descriptor);
    }
}
