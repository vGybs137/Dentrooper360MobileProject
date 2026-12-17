using Dentrooper360SyncService.Worker.Tenant;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Data;

/// <summary>
/// Resolves the active tenant's <see cref="CoreDatabase"/> from <see cref="ITenantRuntimeAccessor"/>.
/// </summary>
public sealed class TenantScopedCoreDatabase(ITenantRuntimeAccessor runtime) : ICoreDatabase
{
    public Task<T> ExecuteAsync<T>(
        Func<SqlConnection, CancellationToken, Task<T>> command,
        CancellationToken cancellationToken)
    {
        var current = runtime.Current
            ?? throw new InvalidOperationException("No tenant runtime is active for Core database access.");

        return current.Database.ExecuteAsync(command, cancellationToken);
    }
}
