using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Data;

public interface ICoreDatabase
{
    Task<T> ExecuteAsync<T>(Func<SqlConnection, CancellationToken, Task<T>> command, CancellationToken cancellationToken);
}
