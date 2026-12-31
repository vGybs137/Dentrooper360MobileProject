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

        Dictionary<string, string?> settings = new()
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Trusted_Connection=True;",
            ["Jwt:Issuer"] = TestJwt.Issuer,
            ["Jwt:CoreAudience"] = TestJwt.CoreAudience,
            ["Jwt:DeviceAudience"] = TestJwt.DeviceAudience,
            ["Jwt:CoreSigningKey"] = TestJwt.CoreSigningKey,
            ["Jwt:DeviceSigningKey"] = TestJwt.DeviceSigningKey,
            ["Jwt:CoreAccessTokenLifetimeMinutes"] = "60",
            ["Jwt:CoreRefreshInactivityDays"] = "90",
            ["Jwt:DeviceAccessTokenLifetimeMinutes"] = "10",
            ["Jwt:DeviceRefreshInactivityDays"] = "30",
            ["Jwt:ProviderSessionInactivityDays"] = "7",
            ["Jwt:ProviderSessionAbsoluteLifetimeDays"] = "30",
            ["Jwt:RegistrationRecoveryInactivityDays"] = "365",
            ["Crm:BaseUrl"] = "https://crm.dentrooper.com/",
            ["Crm:ApiKey"] = FakeCrmCustomerValidationClient.ApiKey,
            ["CoreSync:ClinicalApplyEnabled"] = "true"
        };

        foreach ((string key, string? value) in settings)
            builder.UseSetting(key, value);

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(settings);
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
        CorePushHttp.AttachServices(client, Services);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.Database.EnsureCreated();
        SeedDesktopProviderRole(db);

        return client;
    }

    private static void SeedDesktopProviderRole(ClinicDbContext db)
    {
        string providerRoleId = CoreSyncIdHelper.BuildId(Guid.Empty, "provider");
        if (db.LegacyRoles.Any(role => role.Id == providerRoleId))
            return;

        db.LegacyRoles.Add(new LegacyRole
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
