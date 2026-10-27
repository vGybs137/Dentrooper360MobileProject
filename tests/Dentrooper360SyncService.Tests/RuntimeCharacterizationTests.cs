using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Cryptography;
using Microsoft.Data.SqlClient;
using Xunit;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing.Maintenance;
using Dentrooper360SyncService.Licensing.Reader;
using Dentrooper360SyncService.Licensing.Validator;
using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Scheduling;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dentrooper360SyncService.Tests;

public class MaintenanceCharacterizationTests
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

public class LicenseColumnCharacterizationTests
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

public class CoreDatabaseConfigurationTests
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

public class ServiceDeploymentCharacterizationTests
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

public class WorkerShutdownCharacterizationTests
{
    [Fact]
    public async Task Cancellation_during_the_sync_delay_reaches_the_stop_log()
    {
        var logger = new ListLogger();
        using var directory = new TempConfigDirectory();
        var deployment = directory.Read(new ConfigurationBuilder().Build());
        var worker = new Worker(
            new LoggerAdapter<Worker>(logger),
            new ValidLicense(),
            deployment,
            new FakeLifetime(),
            new SyncScheduler(
                new TenantSyncCoordinator(
                    new NoOpSyncEngine(NullLogger<NoOpSyncEngine>.Instance),
                    new TenantExecutionLock(),
                    NullLogger<TenantSyncCoordinator>.Instance),
                NullLogger<SyncScheduler>.Instance));

        await worker.StartAsync(CancellationToken.None);
        Assert.True(SpinWait.SpinUntil(
            () => logger.Messages.Exists(message => message.Contains("started in OnPremise", StringComparison.Ordinal)),
            TimeSpan.FromSeconds(2)));
        await worker.StopAsync(CancellationToken.None);

        Assert.Contains(logger.Messages, message => message.Contains("Dentrooper360SyncService stopping.", StringComparison.Ordinal));
    }

    private sealed class ValidLicense : IClientLicenseValidator
    {
        public Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new LicenseValidationResult(LicenseValidationStatus.Valid, "CUST", null));
    }

    private sealed class FakeLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication()
        {
        }
    }
}

public class CipherRoundTripTests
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
