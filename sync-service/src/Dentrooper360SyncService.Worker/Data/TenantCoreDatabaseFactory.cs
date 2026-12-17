using System.Collections.Concurrent;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Data;

/// <summary>
/// Builds and caches per-tenant <see cref="CoreDatabase"/> instances from tenant folder SQL secrets.
/// </summary>
public sealed class TenantCoreDatabaseFactory : ITenantCoreDatabaseFactory
{
    private readonly ConcurrentDictionary<string, CoreDatabase> _cache = new(StringComparer.OrdinalIgnoreCase);

    public CoreDatabase GetDatabase(TenantRegistration tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenant.CustomerId);

        if (!tenant.HasDatabaseConfiguration)
        {
            throw new InvalidOperationException(
                $"Tenant {tenant.CustomerId} is missing Server, Database, or RuntimeSqlLogin.");
        }

        return _cache.GetOrAdd(tenant.CustomerId, _ => Create(tenant));
    }

    public void Invalidate(string customerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        _cache.TryRemove(customerId, out _);
    }

    public void InvalidateAll() => _cache.Clear();

    private static CoreDatabase Create(TenantRegistration tenant)
    {
        var password = InstalledServiceSettings.ReadRuntimePassword(tenant.ConfigDirectory);
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = tenant.Server,
            InitialCatalog = tenant.Database,
            UserID = tenant.RuntimeSqlLogin,
            Password = password,
        };

        return CoreDatabase.FromConnectionString(builder.ConnectionString);
    }
}
