using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class TenantResourceTests
{
    [Fact]
    public void Clinic_settings_resolver_uses_the_stored_url_and_key()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var tenantDir = WriteCloudTenant(root, customerId, clinicApiUrl: "https://tenant.example/");
        WriteClinicApiKey(tenantDir, "tenant-secret");

        var resolver = new TenantClinicSettingsResolver();
        var registration = CreateRegistration(customerId, tenantDir, "https://tenant.example/");

        var settings = resolver.Resolve(registration);

        Assert.True(settings.IsConfigured);
        Assert.Equal("https://tenant.example", settings.BaseUrl);
        Assert.Equal("tenant-secret", settings.ApiKey);
        Assert.Equal(customerId, settings.CustomerId);
    }

    [Fact]
    public void Clinic_settings_resolver_is_not_configured_without_a_stored_key()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var tenantDir = WriteCloudTenant(root, customerId, clinicApiUrl: "https://tenant.example/");

        var resolver = new TenantClinicSettingsResolver();
        var settings = resolver.Resolve(CreateRegistration(customerId, tenantDir, "https://tenant.example/"));

        Assert.False(settings.IsConfigured);
        Assert.Equal("https://tenant.example", settings.BaseUrl);
        Assert.Null(settings.ApiKey);
    }

    [Fact]
    public void Clinic_settings_resolver_uses_appsettings_when_the_tenant_stores_neither_url_nor_key()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var tenantDir = WriteCloudTenant(root, customerId);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:BaseUrl"] = "https://clinic.example",
                ["Clinic:ApiKey"] = "app-key",
            })
            .Build();

        var settings = new TenantClinicSettingsResolver(configuration)
            .Resolve(CreateRegistration(customerId, tenantDir));

        Assert.True(settings.IsConfigured);
        Assert.Equal("https://clinic.example", settings.BaseUrl);
        Assert.Equal("app-key", settings.ApiKey);
        Assert.Equal(customerId, settings.CustomerId);
    }

    [Fact]
    public void Clinic_settings_resolver_keeps_a_stored_url_and_key_ahead_of_appsettings()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var tenantDir = WriteCloudTenant(root, customerId, clinicApiUrl: "https://tenant.example/");
        WriteClinicApiKey(tenantDir, "tenant-secret");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:BaseUrl"] = "https://appsettings.example",
                ["Clinic:ApiKey"] = "app-key",
            })
            .Build();

        var settings = new TenantClinicSettingsResolver(configuration)
            .Resolve(CreateRegistration(customerId, tenantDir, "https://tenant.example/"));

        Assert.Equal("https://tenant.example", settings.BaseUrl);
        Assert.Equal("tenant-secret", settings.ApiKey);
    }

    [Fact]
    public void Clinic_settings_resolver_rejects_a_public_http_url()
    {
        using var root = new TempTenantRoot(createLayout: false);
        Directory.CreateDirectory(root.Path);
        WriteClinicApiKey(root.Path, "tenant-secret");

        var resolver = new TenantClinicSettingsResolver();
        var registration = new TenantRegistration(
            Guid.NewGuid().ToString("D"),
            "product",
            Enabled: true,
            root.Path,
            "server",
            "db",
            "login",
            "http://clinic.example");

        var settings = resolver.Resolve(registration);

        Assert.False(settings.IsConfigured);
        Assert.Null(settings.BaseUrl);
        Assert.Equal("tenant-secret", settings.ApiKey);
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
    public async Task Auth_session_provider_keeps_isolated_sessions_and_uses_the_shared_api_key()
    {
        using var root = new TempTenantRoot();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();
        var dirA = WriteCloudTenant(root, customerA);
        var dirB = WriteCloudTenant(root, customerB);
        WriteClinicApiKey(dirA, "key-a");
        WriteClinicApiKey(dirB, "key-b");

        var api = new RecordingVerifyClinicApi();
        var clinicResolver = new TenantClinicSettingsResolver();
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
        Assert.Equal(RefreshTokenFor(customerA), new DpapiCoreAuthRefreshTokenStore(dirA).Read()!.RefreshToken);
        Assert.Equal(RefreshTokenFor(customerB), new DpapiCoreAuthRefreshTokenStore(dirB).Read()!.RefreshToken);

        var installationA = new FileCoreInstallationIdStore(dirA).GetOrCreate();
        var installationB = new FileCoreInstallationIdStore(dirB).GetOrCreate();
        Assert.NotEqual(installationA, installationB);
        Assert.Equal([installationA, installationB], api.VerifyInstallationIds);
        Assert.Equal(installationA, new DpapiCoreAuthRefreshTokenStore(dirA).Read()!.InstallationId);

        provider.Remove(customerA.ToString("D"));
        Assert.Contains(RefreshTokenFor(customerA), api.RevokedRefreshTokens);
        Assert.False(provider.TryGet(customerA.ToString("D"), out _));
        Assert.Null(new DpapiCoreAuthRefreshTokenStore(dirA).Read());
        Assert.NotNull(new DpapiCoreAuthRefreshTokenStore(dirB).Read());
        Assert.False((await sessionA.GetAccessTokenAsync(CancellationToken.None)).Succeeded);
        Assert.True((await sessionB.GetAccessTokenAsync(CancellationToken.None)).Succeeded);
        Assert.NotSame(sessionA, provider.GetOrCreate(CreateRegistration(customerA, dirA)));
        Assert.Equal(installationA, new FileCoreInstallationIdStore(dirA).GetOrCreate());
    }

    [Fact]
    public void Auth_session_provider_remove_deletes_persisted_block_before_session_is_loaded_in_memory()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid();
        var dir = WriteCloudTenant(root, customerId, clinicApiUrl: "https://a.example/");
        WriteSqlPassword(dir, "sql-a");
        WriteClinicApiKey(dir, "key-a");

        new DpapiCoreAuthRefreshTokenStore(dir).Write(new CoreAuthPersistedRefresh
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            CustomerId = customerId,
            ProductId = "prod-a",
            State = CoreAuthPersistedRefresh.BlockedState,
            BlockedReason = CoreAuthErrorCodes.SessionRevoked,
            UpdatedAt = DateTimeOffset.UtcNow,
        });

        var deployment = new ServiceDeployment(new ConfigurationBuilder().Build(), root.Path);
        using var registry = new Dentrooper360SyncService.Worker.Configuration.Tenant.DeploymentTenantRegistry(
            deployment,
            NullLoggerFactory.Instance,
            root.Path);
        var clinicResolver = new TenantClinicSettingsResolver();
        var provider = new TenantAuthSessionProvider(
            new RecordingVerifyClinicApi(),
            new TenantRefreshTokenStoreFactory(),
            clinicResolver,
            NullLoggerFactory.Instance,
            registry);

        Assert.False(provider.TryGet(customerId.ToString("D"), out _));
        provider.Remove(customerId.ToString("D"));
        Assert.Null(new DpapiCoreAuthRefreshTokenStore(dir).Read());
    }

    private static string RefreshTokenFor(Guid customerId) => $"rt_{customerId:N}_{new string('A', 16)}";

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

    private sealed class RecordingVerifyClinicApi : ICoreAuthApi
    {
        public List<string?> VerifyApiKeys { get; } = [];

        public List<string> VerifyInstallationIds { get; } = [];

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            string installationId,
            string? apiKey,
            CancellationToken cancellationToken)
        {
            VerifyApiKeys.Add(apiKey);
            VerifyInstallationIds.Add(installationId);
            return Task.FromResult(new ClinicHttpResult<VerifyCustomerResponse>(
                true,
                200,
                new VerifyCustomerResponse
                {
                    AccessToken = $"access-{customerId:N}",
                    RefreshToken = RefreshTokenFor(customerId),
                    ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                    CustomerId = customerId.ToString("D"),
                    ProductId = productId,
                },
                null));
        }

        public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
            Task.FromResult(new ClinicHttpResult<RefreshResponse>(false, 401, null, "unused"));

        public List<string> RevokedRefreshTokens { get; } = [];

        public Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken)
        {
            RevokedRefreshTokens.Add(refreshToken);
            return Task.FromResult(true);
        }
    }
}
