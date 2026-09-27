using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Data;

public sealed class CoreDatabase(IConfiguration configuration)
{
    private readonly string _connectionString = CreateConnectionString(configuration);

    public async Task<T> ExecuteAsync<T>(Func<SqlConnection, CancellationToken, Task<T>> command, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return await command(connection, cancellationToken);
    }

    private static string CreateConnectionString(IConfiguration configuration)
    {
        var configured = configuration.GetConnectionString("Core");
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException("Connection string 'Core' is not configured.");
        }

        var builder = new SqlConnectionStringBuilder(configured)
        {
            Encrypt = SqlConnectionEncryptOption.Mandatory,
            TrustServerCertificate = true,
        };
        return builder.ConnectionString;
    }
}
