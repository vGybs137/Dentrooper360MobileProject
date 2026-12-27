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

    public void Remove(string customerId) =>
        RemoveAsync(customerId).GetAwaiter().GetResult();

    public async Task RemoveAsync(string customerId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        var trimmed = customerId.Trim();
        var registration = FindRegistration(trimmed);
        string? refreshToken = null;

        if (_sessions.TryGetValue(trimmed, out var session))
        {
            try
            {
                // Quiesce first so a completed renewal cannot persist a token we then fail to revoke.
                refreshToken = session.InvalidateAndTakeRefreshToken();
            }
            finally
            {
                _sessions.TryRemove(new KeyValuePair<string, ICoreAuthSessionService>(trimmed, session));
            }
        }
        else
        {
            refreshToken = TakePersistedRefreshToken(registration);
        }

        await RevokeBestEffortAsync(refreshToken, registration, cancellationToken);
    }

    public void Clear() =>
        ClearAsync().GetAwaiter().GetResult();

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        foreach (var customerId in _sessions.Keys.ToArray())
        {
            await RemoveAsync(customerId, cancellationToken);
        }

        if (_tenantRegistry is null)
        {
            return;
        }

        foreach (var tenant in _tenantRegistry.GetAllTenants())
        {
            if (string.IsNullOrWhiteSpace(tenant.CustomerId) || _sessions.ContainsKey(tenant.CustomerId))
            {
                continue;
            }

            await RemoveAsync(tenant.CustomerId, cancellationToken);
        }
    }

    private TenantRegistration? FindRegistration(string customerId)
    {
        if (_tenantRegistry is null)
        {
            return null;
        }

        _tenantRegistry.Reload();
        return _tenantRegistry.GetAllTenants().FirstOrDefault(tenant =>
            string.Equals(tenant.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
    }

    private string? TakePersistedRefreshToken(TenantRegistration? registration)
    {
        if (registration is null || string.IsNullOrWhiteSpace(registration.ConfigDirectory))
        {
            return null;
        }

        var store = _refreshTokenStoreFactory.Create(registration.ConfigDirectory);
        string? refreshToken = null;
        try
        {
            var persisted = store.Read();
            if (persisted is { IsBlocked: false }
                && !string.IsNullOrWhiteSpace(persisted.RefreshToken))
            {
                refreshToken = persisted.RefreshToken;
            }
        }
        catch (InvalidOperationException)
        {
            // Unreadable credentials cannot be revoked. Local deletion still proceeds.
        }

        store.Delete();
        return refreshToken;
    }

    private async Task RevokeBestEffortAsync(
        string? refreshToken,
        TenantRegistration? registration,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var clinicApiBaseUrl = registration is null
            ? null
            : _clinicSettingsResolver.Resolve(registration).BaseUrl;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            var revoked = await _authApi.RevokeAsync(refreshToken, clinicApiBaseUrl, timeout.Token);
            if (!revoked)
            {
                _loggerFactory.CreateLogger<TenantAuthSessionProvider>().LogWarning(
                    "Core session revocation did not succeed for customer {CustomerId}. Local credentials were still deleted.",
                    registration?.CustomerId);
            }
        }
        catch (Exception exception) when (
            exception is OperationCanceledException or HttpRequestException or TaskCanceledException)
        {
            _loggerFactory.CreateLogger<TenantAuthSessionProvider>().LogWarning(
                exception,
                "Core session revocation failed for customer {CustomerId}. Local credentials were still deleted.",
                registration?.CustomerId);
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
