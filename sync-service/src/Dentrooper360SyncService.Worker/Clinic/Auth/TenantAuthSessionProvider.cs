using System.Collections.Concurrent;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Caches one <see cref="CoreAuthSessionService"/> per customer with a tenant-scoped refresh store and API key.
/// </summary>
public sealed class TenantAuthSessionProvider : ITenantAuthSessionProvider
{
    private readonly ConcurrentDictionary<string, ICoreAuthSessionService> _sessions =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly IClinicApiClient _clinicApi;
    private readonly ITenantRefreshTokenStoreFactory _refreshTokenStoreFactory;
    private readonly ITenantClinicSettingsResolver _clinicSettingsResolver;
    private readonly ILoggerFactory _loggerFactory;
    private readonly TimeProvider _timeProvider;

    public TenantAuthSessionProvider(
        IClinicApiClient clinicApi,
        ITenantRefreshTokenStoreFactory refreshTokenStoreFactory,
        ITenantClinicSettingsResolver clinicSettingsResolver,
        ILoggerFactory loggerFactory)
        : this(clinicApi, refreshTokenStoreFactory, clinicSettingsResolver, loggerFactory, TimeProvider.System)
    {
    }

    public TenantAuthSessionProvider(
        IClinicApiClient clinicApi,
        ITenantRefreshTokenStoreFactory refreshTokenStoreFactory,
        ITenantClinicSettingsResolver clinicSettingsResolver,
        ILoggerFactory loggerFactory,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(clinicApi);
        ArgumentNullException.ThrowIfNull(refreshTokenStoreFactory);
        ArgumentNullException.ThrowIfNull(clinicSettingsResolver);
        ArgumentNullException.ThrowIfNull(loggerFactory);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _clinicApi = clinicApi;
        _refreshTokenStoreFactory = refreshTokenStoreFactory;
        _clinicSettingsResolver = clinicSettingsResolver;
        _loggerFactory = loggerFactory;
        _timeProvider = timeProvider;
    }

    public ICoreAuthSessionService GetOrCreate(TenantRegistration tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenant.CustomerId);

        return _sessions.GetOrAdd(tenant.CustomerId, _ => CreateSession(tenant));
    }

    public bool TryGet(string customerId, out ICoreAuthSessionService? session)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        if (_sessions.TryGetValue(customerId, out var existing))
        {
            session = existing;
            return true;
        }

        session = null;
        return false;
    }

    public void Remove(string customerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        if (_sessions.TryRemove(customerId, out var session))
        {
            session.Invalidate();
        }
    }

    public void Clear()
    {
        foreach (var customerId in _sessions.Keys.ToArray())
        {
            Remove(customerId);
        }
    }

    private ICoreAuthSessionService CreateSession(TenantRegistration tenant)
    {
        var clinic = _clinicSettingsResolver.Resolve(tenant);
        var store = _refreshTokenStoreFactory.Create(tenant.ConfigDirectory);
        return new CoreAuthSessionService(
            _clinicApi,
            store,
            _loggerFactory.CreateLogger<CoreAuthSessionService>(),
            _timeProvider,
            clinic.ApiKey);
    }
}
