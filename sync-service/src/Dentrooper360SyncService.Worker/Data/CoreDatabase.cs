using Dentrooper360SyncService.Configuration;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Data;

public sealed class CoreDatabase : ICoreDatabase
{
    private readonly string _connectionString;

    public CoreDatabase(IConfiguration configuration)
        : this(configuration, InstalledServiceSettings.DefaultDirectory)
    {
    }

    internal CoreDatabase(IConfiguration configuration, string configDirectory)
    {
        _connectionString = CreateConnectionString(configuration, configDirectory);
    }

    internal CoreDatabase(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = ApplyTransportSecurity(connectionString);
    }

    /// <summary>
    /// Creates a database accessor from an already-assembled connection string (per-tenant factory path).
    /// </summary>
    public static CoreDatabase FromConnectionString(string connectionString) => new(connectionString);

    internal string ConnectionString => _connectionString;

    public async Task<T> ExecuteAsync<T>(Func<SqlConnection, CancellationToken, Task<T>> command, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return await command(connection, cancellationToken);
    }

    private static string CreateConnectionString(IConfiguration configuration, string configDirectory)
    {
        var configured = configuration.GetConnectionString("Core");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return ApplyTransportSecurity(configured);
        }

        var installed = InstalledServiceSettings.Read(configDirectory);
        if (installed is null
            || string.IsNullOrWhiteSpace(installed.Server)
            || string.IsNullOrWhiteSpace(installed.Database)
            || string.IsNullOrWhiteSpace(installed.RuntimeSqlLogin))
        {
            throw new InvalidOperationException(
                "Connection string 'Core' is not configured, and the installed service configuration is missing.");
        }

        var password = InstalledServiceSettings.ReadRuntimePassword(configDirectory);
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = installed.Server,
            InitialCatalog = installed.Database,
            UserID = installed.RuntimeSqlLogin,
            Password = password,
        };
        return ApplyTransportSecurity(builder.ConnectionString);
    }

    internal static string ApplyTransportSecurity(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        builder.Encrypt = SqlConnectionEncryptOption.Mandatory;
        builder.TrustServerCertificate = IsLocalSqlServer(builder.DataSource);
        return builder.ConnectionString;
    }

    internal static bool IsLocalSqlServer(string? dataSource)
    {
        if (string.IsNullOrWhiteSpace(dataSource))
        {
            return false;
        }

        var host = dataSource.Split('\\', ',', ';')[0].Trim().Trim('[', ']');
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals("(local)", StringComparison.OrdinalIgnoreCase)
            || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)
            || host == "."
            || host == "127.0.0.1"
            || host.Equals("::1", StringComparison.OrdinalIgnoreCase);
    }
}
