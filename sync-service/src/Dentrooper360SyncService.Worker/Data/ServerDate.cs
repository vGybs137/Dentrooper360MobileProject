using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Data;

public sealed class ServerDate(CoreDatabase database) : IServerDate
{
    public Task<DateTime> GetAsync(CancellationToken cancellationToken) =>
        database.ExecuteAsync(GetAsync, cancellationToken);

    public static async Task<DateTime> GetAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("""
            SELECT DATEADD(DAY, 0, DATEDIFF(DAY, 0, GETDATE())) AS [DATETIME]
            """,
            connection);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        if (value is not DateTime serverDate)
        {
            throw new InvalidOperationException("The server date query did not return a date.");
        }

        return serverDate;
    }
}
