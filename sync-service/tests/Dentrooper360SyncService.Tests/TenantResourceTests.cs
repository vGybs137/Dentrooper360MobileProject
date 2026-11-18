using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public class TenantResourceTests
{
    [Fact]
    public void Clinic_settings_resolver_reads_tenant_dpapi_api_key_without_appsettings_fallback()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var tenantDir = WriteCloudTenant(root, customerId, clinicApiUrl: "https://tenant.example/");
        WriteClinicApiKey(tenantDir, "tenant-secret");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:ApiKey"] = "shared-secret",
                ["Clinic:BaseUrl"] = "https://shared.example/",
            })
            .Build();

        var resolver = new TenantClinicSettingsResolver(configuration, allowConfigurationFallback: false);
        var registration = CreateRegistration(customerId, tenantDir, "https://tenant.example/");

        var settings = resolver.Resolve(registration);

        Assert.True(settings.IsConfigured);
        Assert.Equal("https://tenant.example/", settings.BaseUrl);
        Assert.Equal("tenant-secret", settings.ApiKey);
        Assert.Equal(customerId, settings.CustomerId);
    }

    [Fact]
    public void Clinic_settings_resolver_skips_incomplete_cloud_tenant_without_shared_key_fallback()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var tenantDir = WriteCloudTenant(root, customerId, clinicApiUrl: "https://tenant.example/");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:ApiKey"] = "shared-secret",
            })
            .Build();

        var resolver = new TenantClinicSettingsResolver(configuration, allowConfigurationFallback: false);
        var settings = resolver.Resolve(CreateRegistration(customerId, tenantDir, "https://tenant.example/"));

        Assert.False(settings.IsConfigured);
        Assert.Null(settings.ApiKey);
    }

    [Fact]
    public void Clinic_settings_resolver_allows_appsettings_fallback_for_on_prem()
    {
        using var root = new TempTenantRoot(createLayout: false);
        Directory.CreateDirectory(root.Path);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:ApiKey"] = "onprem-secret",
                ["Clinic:BaseUrl"] = "https://onprem.example/",
            })
            .Build();

        var resolver = new TenantClinicSettingsResolver(configuration, allowConfigurationFallback: true);
        var registration = new TenantRegistration(
            Guid.NewGuid().ToString("D"),
            "product",
            Enabled: true,
            root.Path,
            "server",
            "db",
            "login");

        var settings = resolver.Resolve(registration);

        Assert.True(settings.IsConfigured);
        Assert.Equal("onprem-secret", settings.ApiKey);
        Assert.Equal("https://onprem.example/", settings.BaseUrl);
    }

    [Fact]
    public void Core_database_factory_builds_distinct_connection_strings_per_tenant()
    {
        using var root = new TempTenantRoot();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();
        var dirA = WriteCloudTenant(root, customerA, server: "sql-a", database: "db-a", login: "login-a");
        var dirB = WriteCloudTenant(root, customerB, server: "sql-b", database: "db-b", login: "login-b");
        WriteSqlPassword(dirA, "password-a");
        WriteSqlPassword(dirB, "password-b");

        var factory = new TenantCoreDatabaseFactory();
        var databaseA = factory.GetDatabase(CreateRegistration(customerA, dirA, server: "sql-a", database: "db-a", login: "login-a"));
        var databaseB = factory.GetDatabase(CreateRegistration(customerB, dirB, server: "sql-b", database: "db-b", login: "login-b"));

        Assert.Same(databaseA, factory.GetDatabase(CreateRegistration(customerA, dirA, server: "sql-a", database: "db-a", login: "login-a")));
        Assert.NotSame(databaseA, databaseB);

        var builderA = new SqlConnectionStringBuilder(databaseA.ConnectionString);
        var builderB = new SqlConnectionStringBuilder(databaseB.ConnectionString);
        Assert.Equal("sql-a", builderA.DataSource);
        Assert.Equal("db-a", builderA.InitialCatalog);
        Assert.Equal("login-a", builderA.UserID);
        Assert.Equal("password-a", builderA.Password);
        Assert.Equal("sql-b", builderB.DataSource);
        Assert.Equal("password-b", builderB.Password);
    }

    [Fact]
    public void Refresh_token_store_factory_isolates_tenant_directories()
    {
        using var root = new TempTenantRoot();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();
        var dirA = WriteCloudTenant(root, customerA);
        var dirB = WriteCloudTenant(root, customerB);

        var factory = new TenantRefreshTokenStoreFactory();
        var storeA = factory.Create(dirA);
        var storeB = factory.Create(dirB);

        storeA.Write(new CoreAuthPersistedRefresh
        {
            RefreshToken = "refresh-a",
            CustomerId = customerA,
            ProductId = "prod",
        });
        storeB.Write(new CoreAuthPersistedRefresh
        {
            RefreshToken = "refresh-b",
            CustomerId = customerB,
            ProductId = "prod",
        });

        Assert.Equal("refresh-a", storeA.Read()!.RefreshToken);
        Assert.Equal("refresh-b", storeB.Read()!.RefreshToken);
        Assert.True(File.Exists(Path.Combine(dirA, DpapiCoreAuthRefreshTokenStore.FileName)));
        Assert.True(File.Exists(Path.Combine(dirB, DpapiCoreAuthRefreshTokenStore.FileName)));
    }

    [Fact]
    public async Task Auth_session_provider_keeps_isolated_sessions_and_api_keys()
    {
        using var root = new TempTenantRoot();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();
        var dirA = WriteCloudTenant(root, customerA);
        var dirB = WriteCloudTenant(root, customerB);
        WriteClinicApiKey(dirA, "key-a");
        WriteClinicApiKey(dirB, "key-b");

        var api = new RecordingVerifyClinicApi();
        var clinicResolver = new TenantClinicSettingsResolver(new ConfigurationBuilder().Build());
        var provider = new TenantAuthSessionProvider(
            api,
            new TenantRefreshTokenStoreFactory(),
            clinicResolver,
            NullLoggerFactory.Instance);

        var sessionA = provider.GetOrCreate(CreateRegistration(customerA, dirA));
        var sessionB = provider.GetOrCreate(CreateRegistration(customerB, dirB));

        Assert.Same(sessionA, provider.GetOrCreate(CreateRegistration(customerA, dirA)));
        Assert.NotSame(sessionA, sessionB);

        Assert.True((await sessionA.EstablishAsync(customerA, "prod-a", CancellationToken.None)).Succeeded);
        Assert.True((await sessionB.EstablishAsync(customerB, "prod-b", CancellationToken.None)).Succeeded);

        Assert.Equal(["key-a", "key-b"], api.VerifyApiKeys);
        Assert.Equal("refresh-a", new DpapiCoreAuthRefreshTokenStore(dirA).Read()!.RefreshToken);
        Assert.Equal("refresh-b", new DpapiCoreAuthRefreshTokenStore(dirB).Read()!.RefreshToken);

        provider.Remove(customerA.ToString("D"));
        Assert.False(provider.TryGet(customerA.ToString("D"), out _));
        Assert.Null(new DpapiCoreAuthRefreshTokenStore(dirA).Read());
        Assert.NotNull(new DpapiCoreAuthRefreshTokenStore(dirB).Read());
    }

    private static TenantRegistration CreateRegistration(
        Guid customerId,
        string configDirectory,
        string? clinicApiUrl = null,
        string server = "sql",
        string database = "db",
        string login = "login") =>
        new(
            customerId.ToString("D"),
            "prod",
            Enabled: true,
            configDirectory,
            server,
            database,
            login,
            clinicApiUrl);

    private static string WriteCloudTenant(
        TempTenantRoot root,
        Guid customerId,
        string? clinicApiUrl = null,
        string server = "sql",
        string database = "db",
        string login = "login")
    {
        var id = customerId.ToString("D");
        root.WriteTenant(id, enabled: true, server, database, login, clinicApiUrl: clinicApiUrl);
        return TenantLayout.TenantDirectory(root.Path, id);
    }

    private static void WriteSqlPassword(string tenantDirectory, string password)
    {
        var protectedPassword = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(password),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(Path.Combine(tenantDirectory, InstalledServiceSettings.SecretFileName), protectedPassword);
    }

    private static void WriteClinicApiKey(string tenantDirectory, string apiKey)
    {
        var protectedKey = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(apiKey),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(Path.Combine(tenantDirectory, InstalledServiceSettings.ClinicApiSecretFileName), protectedKey);
    }

    private sealed class RecordingVerifyClinicApi : IClinicApiClient
    {
        public List<string?> VerifyApiKeys { get; } = [];

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
            CoreFirstSyncRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken,
            string? apiKey = null)
        {
            VerifyApiKeys.Add(apiKey);
            return Task.FromResult(new ClinicHttpResult<VerifyCustomerResponse>(
                true,
                200,
                new VerifyCustomerResponse
                {
                    AccessToken = $"access-{customerId:N}",
                    RefreshToken = apiKey == "key-a" ? "refresh-a" : "refresh-b",
                    ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                    CustomerId = customerId.ToString("D"),
                    ProductId = productId,
                },
                null));
        }

        public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<RefreshResponse>(false, 401, null, "unused"));
    }
}
