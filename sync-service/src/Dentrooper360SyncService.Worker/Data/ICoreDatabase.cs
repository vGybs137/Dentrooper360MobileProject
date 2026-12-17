using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Data;

public interface ICoreDatabase
{
    Task<T> ExecuteAsync<T>(Func<SqlConnection, CancellationToken, Task<T>> command, CancellationToken cancellationToken);
}
