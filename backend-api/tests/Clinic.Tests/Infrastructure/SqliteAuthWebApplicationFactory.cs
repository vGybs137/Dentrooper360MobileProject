using Clinic.Application.Security.Authentication;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public sealed class SqliteAuthWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly bool _clinicalApplyEnabled;
    private readonly string _dbFilePath = Path.Combine(
        Path.GetTempPath(),
        $"dentrooper360-auth-phase1-{Guid.NewGuid():N}.db");

    public SqliteAuthWebApplicationFactory()
        : this(clinicalApplyEnabled: true)
    {
    }

    public SqliteAuthWebApplicationFactory(bool clinicalApplyEnabled)
    {
        _clinicalApplyEnabled = clinicalApplyEnabled;
    }

    public ManualTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));

    public string ConnectionString =>
        new SqliteConnectionStringBuilder
        {
            DataSource = _dbFilePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            DefaultTimeout = 30,
            ForeignKeys = true
        }.ToString();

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
            ["RateLimiting:AuthPermitLimit"] = "10000",
            ["RateLimiting:SyncPermitLimit"] = "10000",
            ["RateLimiting:SyncAnonymousPermitLimit"] = "10000",
            ["Crm:BaseUrl"] = "https://crm.dentrooper.com/",
            ["Crm:ApiKey"] = FakeCrmCustomerValidationClient.ApiKey,
            ["CoreSync:ClinicalApplyEnabled"] = _clinicalApplyEnabled ? "true" : "false"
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

            string connectionString = ConnectionString;
            services.AddDbContext<ClinicDbContext>(options =>
                options.UseSqlite(connectionString));

            RemoveService(services, descriptor => descriptor.ServiceType == typeof(TimeProvider));
            services.AddSingleton<TimeProvider>(Clock);

            RemoveService(services, descriptor => descriptor.ServiceType == typeof(ICrmCustomerValidationClient));
            services.AddSingleton<ICrmCustomerValidationClient, FakeCrmCustomerValidationClient>();
        });
    }

    public HttpClient CreateClientAndInitializeSqlite()
    {
        HttpClient client = CreateClient();
        CorePushHttp.AttachServices(client, Services);

        using IServiceScope scope = Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode = WAL;");
        db.Database.ExecuteSqlRaw("PRAGMA busy_timeout = 5000;");
        db.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");

        SeedRoles(db);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        SqliteConnection.ClearAllPools();
        TryDelete(_dbFilePath);
        TryDelete(_dbFilePath + "-wal");
        TryDelete(_dbFilePath + "-shm");
    }

    private static void SeedRoles(ClinicDbContext db)
    {
        string receptionRoleId = Clinic.Domain.Auth.ProviderRoleIds.Reception;
        if (!db.LegacyRoles.Any(role => role.Id == receptionRoleId))
        {
            db.LegacyRoles.Add(new LegacyRole
            {
                Id = receptionRoleId,
                Name = "Reception",
                NormalizedName = "RECEPTION",
                SyncScope = MobileSyncScope.FullClinic
            });
        }

        string providerRoleId = CoreSyncIdHelper.BuildId(Guid.Empty, "provider");
        if (!db.LegacyRoles.Any(role => role.Id == providerRoleId))
        {
            db.LegacyRoles.Add(new LegacyRole
            {
                Id = providerRoleId,
                Name = "Provider",
                NormalizedName = "CORE_PROVIDER",
                SyncScope = MobileSyncScope.ProviderPanel
            });
        }

        db.SaveChanges();
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Ignore transient file handle release delays on temp cleanup.
        }
    }

    private static void RemoveService(IServiceCollection services, Func<ServiceDescriptor, bool> predicate)
    {
        foreach (ServiceDescriptor descriptor in services.Where(predicate).ToList())
            services.Remove(descriptor);
    }
}
