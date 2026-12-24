using System.Collections.Concurrent;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Caches one <see cref="CoreAuthSessionService"/> per customer with a tenant-scoped refresh store and API key.
/// </summary>
public sealed class TenantAuthSessionProvider : ITenantAuthSessionProvider
{
    private readonly ConcurrentDictionary<string, ICoreAuthSessionService> _sessions =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly ICoreAuthApi _authApi;
    private readonly ITenantRefreshTokenStoreFactory _refreshTokenStoreFactory;
    private readonly ITenantClinicSettingsResolver _clinicSettingsResolver;
    private readonly ILoggerFactory _loggerFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ITenantRegistry? _tenantRegistry;

    public TenantAuthSessionProvider(
        ICoreAuthApi authApi,
        ITenantRefreshTokenStoreFactory refreshTokenStoreFactory,
        ITenantClinicSettingsResolver clinicSettingsResolver,
        ILoggerFactory loggerFactory)
        : this(authApi, refreshTokenStoreFactory, clinicSettingsResolver, loggerFactory, tenantRegistry: null, TimeProvider.System)
    {
    }

    public TenantAuthSessionProvider(
        ICoreAuthApi authApi,
        ITenantRefreshTokenStoreFactory refreshTokenStoreFactory,
        ITenantClinicSettingsResolver clinicSettingsResolver,
        ILoggerFactory loggerFactory,
        ITenantRegistry tenantRegistry)
        : this(authApi, refreshTokenStoreFactory, clinicSettingsResolver, loggerFactory, tenantRegistry, TimeProvider.System)
    {
    }

    public TenantAuthSessionProvider(
        ICoreAuthApi authApi,
        ITenantRefreshTokenStoreFactory refreshTokenStoreFactory,
        ITenantClinicSettingsResolver clinicSettingsResolver,
        ILoggerFactory loggerFactory,
        TimeProvider timeProvider)
        : this(authApi, refreshTokenStoreFactory, clinicSettingsResolver, loggerFactory, tenantRegistry: null, timeProvider)
    {
    }

    public TenantAuthSessionProvider(
        ICoreAuthApi authApi,
        ITenantRefreshTokenStoreFactory refreshTokenStoreFactory,
        ITenantClinicSettingsResolver clinicSettingsResolver,
        ILoggerFactory loggerFactory,
        ITenantRegistry? tenantRegistry,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(authApi);
        ArgumentNullException.ThrowIfNull(refreshTokenStoreFactory);
        ArgumentNullException.ThrowIfNull(clinicSettingsResolver);
        ArgumentNullException.ThrowIfNull(loggerFactory);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _authApi = authApi;
        _refreshTokenStoreFactory = refreshTokenStoreFactory;
        _clinicSettingsResolver = clinicSettingsResolver;
        _loggerFactory = loggerFactory;
        _tenantRegistry = tenantRegistry;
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
        var trimmed = customerId.Trim();
        if (_sessions.TryGetValue(trimmed, out var session))
        {
            try
            {
                // Invalidate before removal so a replacement session cannot read credentials that are being deleted.
                session.Invalidate();
            }
            finally
            {
                _sessions.TryRemove(new KeyValuePair<string, ICoreAuthSessionService>(trimmed, session));
            }

            return;
        }

        DeletePersistedCredentialIfRegistered(trimmed);
    }

    public void Clear()
    {
        foreach (var customerId in _sessions.Keys.ToArray())
        {
            Remove(customerId);
        }

        if (_tenantRegistry is null)
        {
            return;
        }

        foreach (var tenant in _tenantRegistry.GetAllTenants())
        {
            if (!string.IsNullOrWhiteSpace(tenant.ConfigDirectory))
            {
                _refreshTokenStoreFactory.Create(tenant.ConfigDirectory).Delete();
            }
        }
    }

    private void DeletePersistedCredentialIfRegistered(string customerId)
    {
        if (_tenantRegistry is null)
        {
            return;
        }

        _tenantRegistry.Reload();
        var registration = _tenantRegistry.GetAllTenants().FirstOrDefault(tenant =>
            string.Equals(tenant.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
        if (registration is not null && !string.IsNullOrWhiteSpace(registration.ConfigDirectory))
        {
            _refreshTokenStoreFactory.Create(registration.ConfigDirectory).Delete();
        }
    }

    private ICoreAuthSessionService CreateSession(TenantRegistration tenant)
    {
        var clinic = _clinicSettingsResolver.Resolve(tenant);
        return new CoreAuthSessionService(
            _authApi,
            _refreshTokenStoreFactory.Create(tenant.ConfigDirectory),
            _refreshTokenStoreFactory.CreateInstallationIdStore(tenant.ConfigDirectory),
            _loggerFactory.CreateLogger<CoreAuthSessionService>(),
            _timeProvider,
            clinic.ApiKey);
    }
}
