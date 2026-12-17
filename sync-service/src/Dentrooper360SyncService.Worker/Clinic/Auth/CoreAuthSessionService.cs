using Dentrooper360SyncService.Worker.Configuration;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public sealed class CoreAuthSessionService : ICoreAuthSessionService
{
    private static readonly TimeSpan AccessTokenSkew = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan ProactiveRefreshInterval = TimeSpan.FromHours(4);

    private readonly IClinicApiClient _clinicApi;
    private readonly ICoreAuthRefreshTokenStore _refreshTokenStore;
    private readonly ILogger<CoreAuthSessionService> _logger;
    private readonly TimeProvider _time;
    private readonly string? _clinicApiKey;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private Guid? _customerId;
    private string? _productId;
    private string? _accessToken;
    private string? _refreshToken;
    private DateTimeOffset? _expiresAt;
    private DateTimeOffset? _lastRefreshedAt;

    public CoreAuthSessionService(
        IClinicApiClient clinicApi,
        ICoreAuthRefreshTokenStore refreshTokenStore,
        ILogger<CoreAuthSessionService> logger)
        : this(clinicApi, refreshTokenStore, logger, TimeProvider.System, clinicApiKey: null)
    {
    }

    public CoreAuthSessionService(
        IClinicApiClient clinicApi,
        ICoreAuthRefreshTokenStore refreshTokenStore,
        ILogger<CoreAuthSessionService> logger,
        TimeProvider timeProvider)
        : this(clinicApi, refreshTokenStore, logger, timeProvider, clinicApiKey: null)
    {
    }

    public CoreAuthSessionService(
        IClinicApiClient clinicApi,
        ICoreAuthRefreshTokenStore refreshTokenStore,
        ILogger<CoreAuthSessionService> logger,
        TimeProvider timeProvider,
        string? clinicApiKey)
    {
        _clinicApi = clinicApi;
        _refreshTokenStore = refreshTokenStore;
        _logger = logger;
        _time = timeProvider;
        _clinicApiKey = InstalledServiceSettings.NullIfWhiteSpace(clinicApiKey);
    }

    public bool HasSession =>
        !string.IsNullOrWhiteSpace(_accessToken)
        && !string.IsNullOrWhiteSpace(_refreshToken)
        && _customerId is not null
        && !string.IsNullOrWhiteSpace(_productId);

    public async Task<CoreAuthSessionResult> EstablishAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(customerId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            _customerId = customerId;
            _productId = productId;

            if (TryLoadPersistedRefresh(customerId, productId))
            {
                var refreshed = await RefreshUnlockedAsync(cancellationToken);
                if (refreshed.Succeeded)
                {
                    return refreshed;
                }

                _logger.LogWarning(
                    "Persisted clinic refresh failed for customer {CustomerId}. Falling back to verify-customer. {ErrorMessage}",
                    customerId,
                    refreshed.ErrorMessage);
            }

            return await VerifyUnlockedAsync(customerId, productId, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<CoreAuthTokenResult> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!HasUsableAccessToken())
            {
                if (_customerId is null || string.IsNullOrWhiteSpace(_productId))
                {
                    return CoreAuthTokenResult.Failure("Clinic authentication session has not been established.");
                }

                var ensured = await EnsureFreshUnlockedAsync(cancellationToken);
                if (!ensured.Succeeded)
                {
                    return CoreAuthTokenResult.Failure(ensured.ErrorMessage ?? "Clinic authentication failed.");
                }
            }
            else if (ShouldProactivelyRefresh())
            {
                var refreshed = await EnsureFreshUnlockedAsync(cancellationToken);
                if (!refreshed.Succeeded)
                {
                    _logger.LogWarning(
                        "Proactive clinic token refresh failed. Continuing with the current access token. {ErrorMessage}",
                        refreshed.ErrorMessage);
                }
            }

            return string.IsNullOrWhiteSpace(_accessToken)
                ? CoreAuthTokenResult.Failure("Clinic access token is unavailable.")
                : CoreAuthTokenResult.Success(_accessToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<CoreAuthSessionResult> ForceReauthenticateAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_customerId is null || string.IsNullOrWhiteSpace(_productId))
            {
                return CoreAuthSessionResult.Failure("Clinic authentication session has not been established.");
            }

            return await EnsureFreshUnlockedAsync(cancellationToken, forceRefresh: true);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Invalidate()
    {
        _gate.Wait();
        try
        {
            ClearMemory();
            _refreshTokenStore.Delete();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<CoreAuthSessionResult> EnsureFreshUnlockedAsync(
        CancellationToken cancellationToken,
        bool forceRefresh = false)
    {
        if (!forceRefresh && HasUsableAccessToken() && !ShouldProactivelyRefresh())
        {
            return CoreAuthSessionResult.Success();
        }

        if (!string.IsNullOrWhiteSpace(_refreshToken))
        {
            var refreshed = await RefreshUnlockedAsync(cancellationToken);
            if (refreshed.Succeeded)
            {
                return refreshed;
            }

            _logger.LogWarning(
                "Clinic token refresh failed for customer {CustomerId}. Falling back to verify-customer. {ErrorMessage}",
                _customerId,
                refreshed.ErrorMessage);
        }

        return await VerifyUnlockedAsync(_customerId!.Value, _productId!, cancellationToken);
    }

    private async Task<CoreAuthSessionResult> RefreshUnlockedAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_refreshToken))
        {
            return CoreAuthSessionResult.Failure("Clinic refresh token is missing.");
        }

        var result = await _clinicApi.RefreshAsync(_refreshToken, cancellationToken);
        if (!result.Succeeded || result.Data is null)
        {
            return CoreAuthSessionResult.Failure(result.ErrorMessage ?? "Clinic token refresh failed.");
        }

        ApplySession(
            result.Data.AccessToken,
            result.Data.RefreshToken,
            result.Data.ExpiresAt);
        PersistRefresh();
        return CoreAuthSessionResult.Success();
    }

    private async Task<CoreAuthSessionResult> VerifyUnlockedAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken)
    {
        var result = await _clinicApi.VerifyCustomerAsync(customerId, productId, cancellationToken, _clinicApiKey);
        if (!result.Succeeded || result.Data is null)
        {
            return CoreAuthSessionResult.Failure(result.ErrorMessage ?? "Clinic verify-customer failed.");
        }

        ApplySession(
            result.Data.AccessToken,
            result.Data.RefreshToken,
            result.Data.ExpiresAt);
        PersistRefresh();
        return CoreAuthSessionResult.Success();
    }

    private bool TryLoadPersistedRefresh(Guid customerId, string productId)
    {
        CoreAuthPersistedRefresh? persisted;
        try
        {
            persisted = _refreshTokenStore.Read();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Persisted clinic refresh token could not be read.");
            return false;
        }

        if (persisted is null
            || string.IsNullOrWhiteSpace(persisted.RefreshToken)
            || persisted.CustomerId != customerId
            || !string.Equals(persisted.ProductId, productId, StringComparison.Ordinal))
        {
            return false;
        }

        _refreshToken = persisted.RefreshToken;
        return true;
    }

    private void ApplySession(string accessToken, string refreshToken, DateTimeOffset expiresAt)
    {
        _accessToken = accessToken;
        _refreshToken = refreshToken;
        _expiresAt = expiresAt;
        _lastRefreshedAt = _time.GetUtcNow();
    }

    private void PersistRefresh()
    {
        if (_customerId is null
            || string.IsNullOrWhiteSpace(_productId)
            || string.IsNullOrWhiteSpace(_refreshToken))
        {
            return;
        }

        try
        {
            _refreshTokenStore.Write(new CoreAuthPersistedRefresh
            {
                RefreshToken = _refreshToken,
                CustomerId = _customerId.Value,
                ProductId = _productId,
            });
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Clinic refresh token could not be persisted.");
        }
    }

    private void ClearMemory()
    {
        _customerId = null;
        _productId = null;
        _accessToken = null;
        _refreshToken = null;
        _expiresAt = null;
        _lastRefreshedAt = null;
    }

    private bool HasUsableAccessToken() =>
        !string.IsNullOrWhiteSpace(_accessToken)
        && _expiresAt is { } expiresAt
        && expiresAt - AccessTokenSkew > _time.GetUtcNow();

    private bool ShouldProactivelyRefresh() =>
        _lastRefreshedAt is null
        || _time.GetUtcNow() - _lastRefreshedAt.Value >= ProactiveRefreshInterval;
}
