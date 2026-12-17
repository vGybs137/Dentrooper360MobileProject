using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Cryptography;
using Microsoft.Data.SqlClient;
using Xunit;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Licensing.Maintenance;
using Dentrooper360SyncService.Worker.Licensing.Reader;
using Dentrooper360SyncService.Worker.Licensing.Validator;
using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Scheduling;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dentrooper360SyncService.Tests;

public sealed class MaintenanceCharacterizationTests
{
    private static readonly DateTime ServerDate = new(2026, 1, 15);

    [Fact]
    public void Elapsed_days_are_measured_from_installation_to_the_server_date()
    {
        Assert.True(LicenseMaintenance.IsDue(new DateTime(2020, 1, 1), ServerDate, 30));
        Assert.False(LicenseMaintenance.IsDue(ServerDate.AddDays(-5), ServerDate, 30));
        Assert.False(LicenseMaintenance.IsDue(ServerDate.AddDays(40), ServerDate, 10));
    }

    [Fact]
    public async Task Past_maintenance_window_rejects_the_license()
    {
        var validator = LicenseValidator.Create(
            ServerDate,
            LicenseRow.Encrypted("Is_Valide_License", "true"),
            LicenseRow.Encrypted("Identity", "CUST|branch"),
            LicenseRow.Encrypted("Maintenance_After", "30", new DateTime(2020, 1, 1).Ticks.ToString()));

        var result = await validator.ValidateAsync(CancellationToken.None);

        Assert.Equal(LicenseValidationStatus.Invalid, result.Status);
        Assert.Equal("CUST", result.CustomerId);
    }

    [Fact]
    public async Task Recent_installation_remains_valid()
    {
        var validator = LicenseValidator.Create(
            ServerDate,
            LicenseRow.Encrypted("Is_Valide_License", "true"),
            LicenseRow.Encrypted("Identity", "CUST|branch"),
            LicenseRow.Encrypted("Maintenance_After", "30", ServerDate.AddDays(-5).Ticks.ToString()));

        var result = await validator.ValidateAsync(CancellationToken.None);

        Assert.Equal(LicenseValidationStatus.Valid, result.Status);
        Assert.Equal("CUST", result.CustomerId);
    }
}

public sealed class LicenseColumnCharacterizationTests
{
    [Fact]
    public async Task DbNull_optional_columns_are_absent()
    {
        var validator = LicenseValidator.Create(
            new DateTime(2026, 1, 15),
            new EncryptedLicenseDataRecord(
                LicenseRow.Cipher.Encrypt("Is_Valide_License"),
                LicenseRow.Cipher.Encrypt("true"),
                DBNull.Value,
                DBNull.Value,
                DBNull.Value,
                DBNull.Value),
            new EncryptedLicenseDataRecord(
                LicenseRow.Cipher.Encrypt("Identity"),
                LicenseRow.Cipher.Encrypt("CUST|branch"),
                DBNull.Value,
                DBNull.Value,
                DBNull.Value,
                DBNull.Value));

        var result = await validator.ValidateAsync(CancellationToken.None);

        Assert.Equal(LicenseValidationStatus.Valid, result.Status);
        Assert.Equal("CUST", result.CustomerId);
    }

    [Fact]
    public async Task Missing_required_column_is_invalid()
    {
        var validator = LicenseValidator.Create(
            new DateTime(2026, 1, 15),
            new EncryptedLicenseDataRecord(DBNull.Value, LicenseRow.Cipher.Encrypt("true"), null, null, null, null));

        var result = await validator.ValidateAsync(CancellationToken.None);

        Assert.Equal(LicenseValidationStatus.Invalid, result.Status);
        Assert.Null(result.CustomerId);
    }

    [Fact]
    public async Task Non_byte_column_is_invalid()
    {
        var validator = LicenseValidator.Create(
            new DateTime(2026, 1, 15),
            new EncryptedLicenseDataRecord(42, LicenseRow.Cipher.Encrypt("true"), null, null, null, null));

        var result = await validator.ValidateAsync(CancellationToken.None);

        Assert.Equal(LicenseValidationStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task Unreadable_maintenance_value_is_invalid()
    {
        var validator = LicenseValidator.Create(
            new DateTime(2026, 1, 15),
            LicenseRow.Encrypted("Maintenance_After", "soon", "not-ticks"));

        var result = await validator.ValidateAsync(CancellationToken.None);

        Assert.Equal(LicenseValidationStatus.Invalid, result.Status);
    }
}

public sealed class CoreDatabaseConfigurationTests
{
    [Fact]
    public void Missing_core_connection_string_and_installed_files_throw_during_construction()
    {
        using var directory = new TempConfigDirectory();

        var exception = Assert.Throws<InvalidOperationException>(
            () => new CoreDatabase(new ConfigurationBuilder().Build(), directory.Path));

        Assert.Contains("Core", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Explicit_connection_string_keeps_mandatory_encryption_and_trusts_the_server_certificate()
    {
        using var directory = new TempConfigDirectory();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Core"] = "Server=sql.example;Database=CoreDb;User ID=sync;Password=secret;",
            })
            .Build();

        var database = new CoreDatabase(configuration, directory.Path);
        var builder = new SqlConnectionStringBuilder(database.ConnectionString);

        Assert.Equal("sql.example", builder.DataSource);
        Assert.Equal("CoreDb", builder.InitialCatalog);
        Assert.Equal(SqlConnectionEncryptOption.Mandatory, builder.Encrypt);
        Assert.True(builder.TrustServerCertificate);
    }

    [Fact]
    public void Local_sql_server_may_trust_its_certificate()
    {
        var database = CoreDatabase.FromConnectionString(
            "Server=localhost;Database=CoreDb;User ID=sync;Password=secret;");
        var builder = new SqlConnectionStringBuilder(database.ConnectionString);

        Assert.Equal(SqlConnectionEncryptOption.Mandatory, builder.Encrypt);
        Assert.True(builder.TrustServerCertificate);
    }

    [Fact]
    public void This_computers_sql_server_name_may_trust_its_certificate()
    {
        var database = CoreDatabase.FromConnectionString(
            $"Server={Environment.MachineName}\\SQLEXPRESS;Database=CoreDb;User ID=sync;Password=secret;");
        var builder = new SqlConnectionStringBuilder(database.ConnectionString);

        Assert.Equal(SqlConnectionEncryptOption.Mandatory, builder.Encrypt);
        Assert.True(builder.TrustServerCertificate);
    }

    [Fact]
    public void Installed_sql_settings_build_the_runtime_connection_string()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""
            {
              "deploymentMode": "OnPremise",
              "server": "sql.example",
              "database": "CoreDb",
              "runtimeSqlLogin": "sync_login"
            }
            """);
        var protectedPassword = ProtectedData.Protect(
            Encoding.UTF8.GetBytes("secret-pass"),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(Path.Combine(directory.Path, "runtime-sql-secret.bin"), protectedPassword);

        var database = new CoreDatabase(new ConfigurationBuilder().Build(), directory.Path);
        var builder = new SqlConnectionStringBuilder(database.ConnectionString);

        Assert.Equal("sql.example", builder.DataSource);
        Assert.Equal("CoreDb", builder.InitialCatalog);
        Assert.Equal("sync_login", builder.UserID);
        Assert.Equal("secret-pass", builder.Password);
        Assert.Equal(SqlConnectionEncryptOption.Mandatory, builder.Encrypt);
        Assert.True(builder.TrustServerCertificate);
    }
}

public sealed class ServiceDeploymentCharacterizationTests
{
    [Fact]
    public void Installed_cloud_mode_is_used()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""{"deploymentMode":"Cloud"}""");

        var deployment = directory.Read(EmptyConfiguration());

        Assert.Equal(ServiceDeploymentMode.Cloud, deployment.Mode);
    }

    [Fact]
    public void Installed_on_premise_mode_is_used()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""{"deploymentMode":"OnPremise"}""");

        var deployment = directory.Read(EmptyConfiguration());

        Assert.Equal(ServiceDeploymentMode.OnPremise, deployment.Mode);
    }

    [Fact]
    public void Unknown_installed_mode_is_a_configuration_error()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""{"deploymentMode":"Satellite"}""");

        var exception = Assert.Throws<InvalidOperationException>(() => directory.Read(EmptyConfiguration()));

        Assert.Contains("OnPremise or Cloud", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unreadable_installed_mode_is_a_configuration_error()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("{");

        var exception = Assert.Throws<InvalidOperationException>(() => directory.Read(EmptyConfiguration()));

        Assert.Contains("could not be read", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_file_uses_configured_cloud_mode()
    {
        using var directory = new TempConfigDirectory();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Deployment:Mode"] = "Cloud" })
            .Build();

        var deployment = directory.Read(configuration);

        Assert.Equal(ServiceDeploymentMode.Cloud, deployment.Mode);
    }

    [Fact]
    public void Missing_file_without_configuration_is_on_premise()
    {
        using var directory = new TempConfigDirectory();

        var deployment = directory.Read(EmptyConfiguration());

        Assert.Equal(ServiceDeploymentMode.OnPremise, deployment.Mode);
    }

    private static IConfiguration EmptyConfiguration() => new ConfigurationBuilder().Build();
}

public sealed class ClinicSettingsCharacterizationTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");

    [Fact]
    public void Missing_clinic_url_and_key_are_not_configured()
    {
        using var directory = new TempConfigDirectory();

        var settings = new ClinicSettings(new ConfigurationBuilder().Build(), directory.Path);

        Assert.False(settings.IsConfigured);
        Assert.Null(settings.BaseUrl);
        Assert.Null(settings.ApiKey);
        Assert.Null(settings.CustomerId);
    }

    [Fact]
    public void Environment_api_key_fills_an_empty_clinic_key()
    {
        using var directory = new TempConfigDirectory();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:BaseUrl"] = "https://clinic.example",
                ["Clinic:ApiKey"] = ""
            })
            .Build();

        ClinicSettings.ApplyEnvironmentApiKey(configuration, "environment-api-key");
        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Equal("environment-api-key", settings.ApiKey);
    }

    [Fact]
    public void Configured_clinic_key_wins_over_the_environment_variable()
    {
        using var directory = new TempConfigDirectory();
        var configuration = ClinicConfiguration("https://clinic.example", "configured-key", null);

        ClinicSettings.ApplyEnvironmentApiKey(configuration, "environment-api-key");
        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Equal("configured-key", settings.ApiKey);
    }

    [Fact]
    public void Appsettings_supply_url_key_and_customer_id()
    {
        using var directory = new TempConfigDirectory();
        var configuration = ClinicConfiguration(
            "https://clinic.example",
            "app-key",
            CustomerId.ToString());

        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.True(settings.IsConfigured);
        Assert.Equal("https://clinic.example", settings.BaseUrl);
        Assert.Equal("app-key", settings.ApiKey);
        Assert.Equal(CustomerId, settings.CustomerId);
    }

    [Fact]
    public void Installed_clinic_settings_are_used()
    {
        using var directory = new TempConfigDirectory();
        directory.Write($$"""
            {
              "deploymentMode": "OnPremise",
              "clinicApiUrl": "https://installed.example",
              "clinicCustomerId": "{{CustomerId}}"
            }
            """);
        WriteClinicApiKey(directory.Path, "installed-key");

        var settings = new ClinicSettings(new ConfigurationBuilder().Build(), directory.Path);

        Assert.True(settings.IsConfigured);
        Assert.Equal("https://installed.example", settings.BaseUrl);
        Assert.Equal("installed-key", settings.ApiKey);
        Assert.Equal(CustomerId, settings.CustomerId);
    }

    [Fact]
    public void Installed_clinic_settings_override_appsettings()
    {
        using var directory = new TempConfigDirectory();
        directory.Write($$"""
            {
              "deploymentMode": "OnPremise",
              "clinicApiUrl": "https://installed.example",
              "clinicCustomerId": "{{CustomerId}}"
            }
            """);
        WriteClinicApiKey(directory.Path, "installed-key");
        var configuration = ClinicConfiguration(
            "https://appsettings.example",
            "app-key",
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee").ToString());

        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Equal("https://installed.example", settings.BaseUrl);
        Assert.Equal("installed-key", settings.ApiKey);
        Assert.Equal(CustomerId, settings.CustomerId);
    }

    [Fact]
    public void Missing_installed_secret_falls_back_to_appsettings_key()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""
            {
              "deploymentMode": "OnPremise",
              "clinicApiUrl": "https://installed.example"
            }
            """);
        var configuration = ClinicConfiguration("https://appsettings.example", "app-key", null);

        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Equal("https://installed.example", settings.BaseUrl);
        Assert.Equal("app-key", settings.ApiKey);
    }

    [Fact]
    public void Public_http_clinic_url_is_rejected()
    {
        using var directory = new TempConfigDirectory();
        var configuration = ClinicConfiguration("http://clinic.example", "app-key", null);

        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Null(settings.BaseUrl);
        Assert.False(settings.IsConfigured);
    }

    [Fact]
    public void Loopback_http_clinic_url_is_accepted()
    {
        using var directory = new TempConfigDirectory();
        var configuration = ClinicConfiguration("http://127.0.0.1:5184", "app-key", null);

        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Equal("http://127.0.0.1:5184", settings.BaseUrl);
        Assert.True(settings.IsConfigured);
    }

    [Fact]
    public void Unreadable_clinic_api_secret_fails_closed()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""{"deploymentMode":"OnPremise","clinicApiUrl":"https://installed.example"}""");
        File.WriteAllBytes(Path.Combine(directory.Path, InstalledServiceSettings.ClinicApiSecretFileName), [1, 2, 3]);

        var exception = Assert.Throws<InvalidOperationException>(
            () => new ClinicSettings(new ConfigurationBuilder().Build(), directory.Path));

        Assert.Contains("clinic API secret", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Invalid_or_empty_customer_id_is_ignored()
    {
        using var directory = new TempConfigDirectory();
        directory.Write("""
            {
              "deploymentMode": "OnPremise",
              "clinicCustomerId": "not-a-guid"
            }
            """);
        var configuration = ClinicConfiguration(null, null, Guid.Empty.ToString());

        var settings = new ClinicSettings(configuration, directory.Path);

        Assert.Null(settings.CustomerId);
    }

    private static IConfiguration ClinicConfiguration(string? baseUrl, string? apiKey, string? customerId) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clinic:BaseUrl"] = baseUrl,
                ["Clinic:ApiKey"] = apiKey,
                ["Clinic:CustomerId"] = customerId,
            })
            .Build();

    private static void WriteClinicApiKey(string directory, string apiKey)
    {
        var protectedKey = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(apiKey),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(Path.Combine(directory, InstalledServiceSettings.ClinicApiSecretFileName), protectedKey);
    }
}

public sealed class WorkerShutdownCharacterizationTests
{
    [Fact]
    public async Task Cancellation_during_the_scheduler_loop_reaches_the_stop_log()
    {
        var logger = new ListLogger();
        using var directory = new TempConfigDirectory();
        var deployment = directory.Read(new ConfigurationBuilder().Build());
        var worker = CreateWorker(logger, deployment);

        await worker.StartAsync(CancellationToken.None);
        // .NET 10 runs BackgroundService.ExecuteAsync on the thread pool, so the start
        // log can arrive after StartAsync returns. Yielding waits avoid SpinWait starvation.
        await WaitForLogAsync(logger, "started in OnPremise");
        await worker.StopAsync(CancellationToken.None);

        Assert.Contains(logger.Messages, message => message.Contains("Dentrooper360SyncService stopping.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cloud_mode_starts_the_multi_tenant_scheduler()
    {
        var logger = new ListLogger();
        using var directory = new TempConfigDirectory();
        directory.Write("""{"deploymentMode":"Cloud"}""");
        var deployment = directory.Read(new ConfigurationBuilder().Build());
        var worker = CreateWorker(logger, deployment);

        await worker.StartAsync(CancellationToken.None);
        await WaitForLogAsync(logger, "started in Cloud");
        await worker.StopAsync(CancellationToken.None);

        Assert.Contains(logger.Messages, message => message.Contains("Dentrooper360SyncService stopping.", StringComparison.Ordinal));
    }

    private static async Task WaitForLogAsync(ListLogger logger, string fragment, TimeSpan? timeout = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(10);
        var deadline = DateTime.UtcNow + limit;
        while (DateTime.UtcNow < deadline)
        {
            if (logger.Messages.Exists(message => message.Contains(fragment, StringComparison.Ordinal)))
            {
                return;
            }

            await Task.Delay(20);
        }

        Assert.Fail(
            $"Timed out waiting for log containing '{fragment}'. Messages:{Environment.NewLine}{string.Join(Environment.NewLine, logger.Messages)}");
    }

    private static Dentrooper360SyncService.Worker.Worker CreateWorker(ListLogger logger, ServiceDeployment deployment) =>
        new(
            new LoggerAdapter<Dentrooper360SyncService.Worker.Worker>(logger),
            deployment,
            new MultiTenantSyncScheduler(
                new EmptyTenantRegistry(),
                new TenantSyncCoordinator(
                    new NoOpSyncEngine(NullLogger<NoOpSyncEngine>.Instance),
                    new TenantExecutionLock(),
                    NullLogger<TenantSyncCoordinator>.Instance),
                new AllowAllTenantSyncEligibility(),
                NullLogger<MultiTenantSyncScheduler>.Instance)
            {
                Interval = TimeSpan.FromMilliseconds(20),
            });

    private sealed class EmptyTenantRegistry : Sync.Registry.ITenantRegistry
    {
        public IReadOnlyList<Sync.Registry.TenantRegistration> GetEnabledTenants() => [];

        public IReadOnlyList<Sync.Registry.TenantRegistration> GetAllTenants() => [];

        public void Reload()
        {
        }
    }
}

public sealed class CipherRoundTripTests
{
    [Fact]
    public void Encrypt_and_decrypt_are_stable_for_the_same_text()
    {
        var cipher = new TripleDesCipher();
        const string plainText = "Identity|CUST";

        var first = cipher.Encrypt(plainText);
        var second = cipher.Encrypt(plainText);

        Assert.Equal(first, second);
        Assert.Equal(plainText, cipher.Decrypt(first));
    }
}

internal static class LicenseRow
{
    public static TripleDesCipher Cipher { get; } = new();

    public static EncryptedLicenseDataRecord Encrypted(string column1, string column2, string? column3 = null) =>
        new(
            Cipher.Encrypt(column1),
            Cipher.Encrypt(column2),
            Cipher.Encrypt(column3 ?? ""),
            Cipher.Encrypt(""),
            Cipher.Encrypt(""),
            Cipher.Encrypt(""));
}

internal static class LicenseValidator
{
    public static ClientLicenseValidator Create(DateTime serverDate, params EncryptedLicenseDataRecord[] rows)
    {
        return new ClientLicenseValidator(
            LicenseRow.Cipher,
            new FakeLicenseDataReader(rows),
            new FakeServerDate(serverDate),
            NullLogger<ClientLicenseValidator>.Instance);
    }
}

internal sealed class FakeLicenseDataReader(params EncryptedLicenseDataRecord[] rows) : ILicenseDataReader
{
    public Task<IReadOnlyList<EncryptedLicenseDataRecord>> ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<EncryptedLicenseDataRecord>>(rows);
}

internal sealed class FakeServerDate(DateTime serverDate) : IServerDate
{
    public Task<DateTime> GetAsync(CancellationToken cancellationToken) => Task.FromResult(serverDate);
}

internal sealed class TempConfigDirectory : IDisposable
{
    public TempConfigDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "d360-sync-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        ConfigPath = System.IO.Path.Combine(Path, "service-config.json");
    }

    public string Path { get; }

    public string ConfigPath { get; }

    public void Write(string json) => File.WriteAllText(ConfigPath, json);

    public ServiceDeployment Read(IConfiguration configuration) => new(configuration, Path);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}

internal sealed class ListLogger : ILogger
{
    private readonly Lock _gate = new();
    private readonly List<string> _messages = [];

    public List<string> Messages
    {
        get
        {
            lock (_gate)
            {
                return [.. _messages];
            }
        }
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (_gate)
        {
            _messages.Add(formatter(state, exception));
        }
    }
}

internal sealed class LoggerAdapter<T>(ILogger inner) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => inner.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => inner.IsEnabled(logLevel);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        inner.Log(logLevel, eventId, state, exception, formatter);
}
