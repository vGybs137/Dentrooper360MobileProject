using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Options;
using Clinic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Clinic.Tests.Infrastructure;

/// <summary>
/// Runs isolated SQL Server authentication/concurrency tests only when
/// CLINIC_SYNC_SQL_INTEGRATION=1 is explicitly set in the environment.
/// Never touches any Core or existing clinic database: creates and drops
/// a unique synthetic catalog Dentrooper360_AuthPhase2Test_&lt;32hex&gt;.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class SqlServerAuthFactAttribute : FactAttribute
{
    public const string OptInEnvironmentVariable = "CLINIC_SYNC_SQL_INTEGRATION";

    public SqlServerAuthFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable(OptInEnvironmentVariable),
                "1",
                StringComparison.Ordinal))
        {
            Skip = $"Set {OptInEnvironmentVariable}=1 to run isolated SQL Server authentication integration tests.";
        }
    }
}

public sealed class ToggleableSaveChangesFailureInterceptor : SaveChangesInterceptor
{
    private int _failNextSaveChanges;

    public void ArmSingleFailure() => Interlocked.Exchange(ref _failNextSaveChanges, 1);

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _failNextSaveChanges, 0) == 1)
        {
            throw new InvalidOperationException(
                "Simulated mid-transaction failure before SaveChangesAsync commit.");
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

public sealed class SqlServerAuthWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string EphemeralCatalogPrefix = "Dentrooper360_AuthPhase2Test_";

    public const string CoreSigningKey = "sqlserver-core-signing-key-phase2-at-least-32-bytes!!";
    public const string DeviceSigningKey = "sqlserver-device-signing-key-phase2-at-least-32-bytes!";
    public const string TestCrmApiKey = "test-crm-api-key-1234567890";

    private readonly string _serverConnectionString;

    public SqlServerAuthWebApplicationFactory()
    {
        string guidSuffix = Guid.NewGuid().ToString("N");
        DatabaseName = $"{EphemeralCatalogPrefix}{guidSuffix}";
        EnsureEphemeralDatabaseName(DatabaseName);

        string serverHost = Environment.GetEnvironmentVariable("CLINIC_AUTH_TEST_SQL_SERVER") ?? "localhost";
        SqlConnectionStringBuilder masterBuilder = new()
        {
            DataSource = serverHost,
            InitialCatalog = "master",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15
        };
        _serverConnectionString = masterBuilder.ConnectionString;

        SqlConnectionStringBuilder testDbBuilder = new(_serverConnectionString)
        {
            InitialCatalog = DatabaseName,
            MultipleActiveResultSets = false
        };
        DatabaseConnectionString = testDbBuilder.ConnectionString;
    }

    public string DatabaseName { get; }

    public string DatabaseConnectionString { get; }

    public ManualTimeProvider Time { get; } =
        new(new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero));

    public ToggleableSaveChangesFailureInterceptor SaveFailureInterceptor { get; } = new();

    public Func<string, string, CrmCustomerValidationResult> CrmValidator { get; set; } =
        static (customerId, productId) => CrmCustomerValidationResult.Valid(customerId, productId);

    public async Task InitializeAsync()
    {
        if (!IsOptedIn())
            return;

        EnsureEphemeralDatabaseName(DatabaseName);

        using IServiceScope scope = Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        await db.Database.MigrateAsync();
        await SeedRolesAsync(db);
    }

    public HttpClient CreateAuthorizedTestClient()
    {
        HttpClient client = CreateClient();
        CorePushHttp.AttachServices(client, Services);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        EnsureEphemeralDatabaseName(DatabaseName);
        builder.UseEnvironment("Testing");

        Dictionary<string, string?> settings = new()
        {
            ["ConnectionStrings:DefaultConnection"] = DatabaseConnectionString,
            [$"{JwtOptions.SectionName}:Issuer"] = TestJwt.Issuer,
            [$"{JwtOptions.SectionName}:CoreAudience"] = TestJwt.CoreAudience,
            [$"{JwtOptions.SectionName}:DeviceAudience"] = TestJwt.DeviceAudience,
            [$"{JwtOptions.SectionName}:CoreSigningKey"] = CoreSigningKey,
            [$"{JwtOptions.SectionName}:DeviceSigningKey"] = DeviceSigningKey,
            [$"{JwtOptions.SectionName}:CoreAccessTokenLifetimeMinutes"] = "60",
            [$"{JwtOptions.SectionName}:CoreRefreshInactivityDays"] = "90",
            [$"{JwtOptions.SectionName}:DeviceAccessTokenLifetimeMinutes"] = "10",
            [$"{JwtOptions.SectionName}:DeviceRefreshInactivityDays"] = "30",
            [$"{JwtOptions.SectionName}:ProviderSessionInactivityDays"] = "7",
            [$"{JwtOptions.SectionName}:ProviderSessionAbsoluteLifetimeDays"] = "30",
            [$"{JwtOptions.SectionName}:RegistrationRecoveryInactivityDays"] = "365",
            [$"{CrmOptions.SectionName}:BaseUrl"] = "https://crm.test.local/",
            [$"{CrmOptions.SectionName}:ApiKey"] = TestCrmApiKey,
            ["RateLimiting:AuthPermitLimit"] = "10000",
            ["RateLimiting:SyncPermitLimit"] = "10000",
            ["RateLimiting:SyncAnonymousPermitLimit"] = "10000",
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
            services.RemoveAll<DbContextOptions<ClinicDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ClinicDbContext>>();
            services.RemoveAll<ClinicDbContext>();
            services.RemoveAll<ICrmCustomerValidationClient>();
            services.RemoveAll<TimeProvider>();

            services.AddSingleton<TimeProvider>(Time);
            services.AddSingleton<ICrmCustomerValidationClient>(
                new DelegatingCrmValidationClient((c, p) => CrmValidator(c, p)));

            services.AddDbContext<ClinicDbContext>(options =>
                options
                    .UseSqlServer(
                        DatabaseConnectionString,
                        sqlOptions => sqlOptions.EnableRetryOnFailure())
                    .AddInterceptors(SaveFailureInterceptor));
        });
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();

        if (!IsOptedIn())
            return;

        EnsureEphemeralDatabaseName(DatabaseName);
        SqlConnection.ClearAllPools();

        await using SqlConnection connection = new(_serverConnectionString);
        await connection.OpenAsync();

        await using SqlCommand command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(N'{DatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{DatabaseName}];
            END
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static bool IsOptedIn() =>
        string.Equals(
            Environment.GetEnvironmentVariable(SqlServerAuthFactAttribute.OptInEnvironmentVariable),
            "1",
            StringComparison.Ordinal);

    private static void EnsureEphemeralDatabaseName(string databaseName)
    {
        bool valid = !string.IsNullOrWhiteSpace(databaseName)
            && databaseName.StartsWith(EphemeralCatalogPrefix, StringComparison.Ordinal)
            && databaseName.Length == EphemeralCatalogPrefix.Length + 32
            && databaseName[EphemeralCatalogPrefix.Length..].All(Uri.IsHexDigit);

        if (!valid)
        {
            throw new InvalidOperationException(
                $"Refusing to run SQL Server auth test against non-ephemeral catalog '{databaseName}'.");
        }
    }

    private static async Task SeedRolesAsync(ClinicDbContext db)
    {
        string receptionRoleId = Clinic.Domain.Auth.ProviderRoleIds.Reception;
        if (!await db.LegacyRoles.AnyAsync(role => role.Id == receptionRoleId))
        {
            db.LegacyRoles.Add(new Clinic.Infrastructure.Persistence.Models.LegacyRole
            {
                Id = receptionRoleId,
                Name = "Reception",
                NormalizedName = "RECEPTION",
                SyncScope = Clinic.Domain.Enums.MobileSyncScope.FullClinic
            });
        }

        string providerRoleId = Clinic.Domain.Auth.ProviderRoleIds.Provider;
        if (!await db.LegacyRoles.AnyAsync(role => role.Id == providerRoleId))
        {
            db.LegacyRoles.Add(new Clinic.Infrastructure.Persistence.Models.LegacyRole
            {
                Id = providerRoleId,
                Name = "Provider",
                NormalizedName = "CORE_PROVIDER",
                SyncScope = Clinic.Domain.Enums.MobileSyncScope.ProviderPanel
            });
        }

        await db.SaveChangesAsync();
    }

    private sealed class DelegatingCrmValidationClient(
        Func<string, string, CrmCustomerValidationResult> callback) : ICrmCustomerValidationClient
    {
        public Task<CrmCustomerValidationResult> ValidateAsync(
            string customerId,
            string productId,
            CancellationToken cancellationToken) =>
            Task.FromResult(callback(customerId, productId));
    }
}
