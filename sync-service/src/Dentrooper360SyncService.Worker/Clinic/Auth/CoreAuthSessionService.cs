using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// One tenant's Core session: a 60-minute access JWT and an opaque, rotating refresh credential.
/// All network calls and credential writes are serialized by a per-tenant gate.
/// </summary>
public sealed class CoreAuthSessionService : ICoreAuthSessionService
{
    /// <summary>Proactive refresh happens once this fraction of the server-issued lifetime has elapsed.</summary>
    private const double RefreshAtLifetimeFraction = 0.8;

    private const string InvalidatedMessage = "Clinic authentication session was reset.";

    private const int MinimumOpaqueRefreshTokenLength = 43;
    private const int MaximumOpaqueRefreshTokenLength = 512;

    private static readonly TimeSpan MaximumExpirySkew = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MinimumAccessLifetime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan InitialRetryDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MaximumRetryDelay = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshCompletionTimeout = TimeSpan.FromSeconds(30);

    private readonly ICoreAuthApi _authApi;
    private readonly ICoreAuthRefreshTokenStore _refreshTokenStore;
    private readonly ICoreInstallationIdStore _installationIdStore;
    private readonly ILogger<CoreAuthSessionService> _logger;
    private readonly TimeProvider _time;
    private readonly string? _clinicApiKey;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private volatile bool _invalidated;

    private Guid? _customerId;
    private string? _productId;
    private bool _loaded;
    private string? _installationId;

    private string? _accessToken;
    private string? _refreshToken;
    private string? _sessionInstallationId;
    private DateTimeOffset? _refreshDueAt;
    private DateTimeOffset? _accessExpiresAt;
    private string? _renewedAfterRejectionToken;

    private string? _blockedReason;
    private int _consecutiveFailures;
    private DateTimeOffset? _retryNotBefore;
    private bool _persistPending;

    public CoreAuthSessionService(
        ICoreAuthApi authApi,
        ICoreAuthRefreshTokenStore refreshTokenStore,
        ICoreInstallationIdStore installationIdStore,
        ILogger<CoreAuthSessionService> logger,
        TimeProvider timeProvider,
        string? clinicApiKey)
    {
        ArgumentNullException.ThrowIfNull(authApi);
        ArgumentNullException.ThrowIfNull(refreshTokenStore);
        ArgumentNullException.ThrowIfNull(installationIdStore);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _authApi = authApi;
        _refreshTokenStore = refreshTokenStore;
        _installationIdStore = installationIdStore;
        _logger = logger;
        _time = timeProvider;
        _clinicApiKey = InstalledServiceSettings.NullIfWhiteSpace(clinicApiKey);
    }

    public bool HasSession =>
        !_invalidated
        && _blockedReason is null
        && _customerId is not null
        && HasUsableAccessToken(_time.GetUtcNow());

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
            if (_invalidated)
            {
                return CoreAuthSessionResult.Failure(InvalidatedMessage);
            }

            if (_customerId != customerId || !string.Equals(_productId, productId, StringComparison.Ordinal))
            {
                ClearMemory();
                _customerId = customerId;
                _productId = productId;
            }

            if (!_loaded)
            {
                var loadError = LoadPersistedUnlocked();
                if (loadError is not null)
                {
                    return CoreAuthSessionResult.Failure(loadError);
                }
            }

            var token = await EnsureAccessTokenUnlockedAsync(cancellationToken);
            return token.Succeeded
                ? CoreAuthSessionResult.Success()
                : CoreAuthSessionResult.Failure(token.ErrorMessage ?? "Clinic authentication failed.");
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
            if (_invalidated)
            {
                return CoreAuthTokenResult.Failure(InvalidatedMessage);
            }

            if (!_loaded)
            {
                return CoreAuthTokenResult.Failure("Clinic authentication session has not been established.");
            }

            return await EnsureAccessTokenUnlockedAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<CoreAuthTokenResult> RenewAfterRejectionAsync(
        string rejectedAccessToken,
        IReadOnlyList<string> errorCodes,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rejectedAccessToken);
        ArgumentNullException.ThrowIfNull(errorCodes);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_invalidated)
            {
                return CoreAuthTokenResult.Failure(InvalidatedMessage);
            }

            if (!_loaded)
            {
                return CoreAuthTokenResult.Failure("Clinic authentication session has not been established.");
            }

            if (_blockedReason is not null)
            {
                return BlockedFailure();
            }

            var now = _time.GetUtcNow();

            // Another request already replaced the rejected token; retry with the current one.
            if (!string.Equals(_accessToken, rejectedAccessToken, StringComparison.Ordinal) && HasUsableAccessToken(now))
            {
                return Success();
            }

            var kind = CoreAuthFailureClassifier.Classify(401, errorCodes);
            var code = CoreAuthFailureClassifier.PrimaryCode(errorCodes);
            switch (kind)
            {
                case CoreAuthFailureKind.Terminal:
                    Block(code ?? CoreAuthErrorCodes.SessionRevoked);
                    return BlockedFailure();

                case CoreAuthFailureKind.AccessTokenRejected:
                case CoreAuthFailureKind.Expired:
                    break;

                default:
                    _logger.LogWarning(
                        "Clinic API rejected the access token for customer {CustomerId} with {ErrorCode}. No renewal attempted.",
                        _customerId,
                        code ?? "no error code");
                    return CoreAuthTokenResult.Failure("Clinic API rejected the access token.");
            }

            if (string.Equals(_renewedAfterRejectionToken, rejectedAccessToken, StringComparison.Ordinal))
            {
                // A freshly renewed token was rejected again; stop instead of rotating on every request.
                RecordFailure(now);
                _logger.LogWarning(
                    "Renewed clinic access token for customer {CustomerId} was rejected again with {ErrorCode}. Retrying after {RetryNotBefore}.",
                    _customerId,
                    code ?? "no error code",
                    _retryNotBefore);
                return CoreAuthTokenResult.Failure("Clinic API rejected the renewed access token.");
            }

            if (IsInBackoff(now))
            {
                return RetryPendingFailure();
            }

            _accessToken = null;
            _accessExpiresAt = null;
            _refreshDueAt = null;
            if (kind == CoreAuthFailureKind.Expired)
            {
                _refreshToken = null;
            }

            var renewed = await RenewUnlockedAsync(cancellationToken);
            if (!renewed.Succeeded)
            {
                return CoreAuthTokenResult.Failure(renewed.ErrorMessage);
            }

            _renewedAfterRejectionToken = _accessToken;
            return Success();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Invalidate() => InvalidateAndTakeRefreshToken();

    public string? InvalidateAndTakeRefreshToken()
    {
        // Set before waiting so an in-flight renewal cannot persist credentials after this call returns.
        _invalidated = true;
        _gate.Wait();
        try
        {
            ClearMemory();
            string? refreshToken = null;
            try
            {
                var persisted = _refreshTokenStore.Read();
                if (persisted is { IsBlocked: false }
                    && !string.IsNullOrWhiteSpace(persisted.RefreshToken))
                {
                    refreshToken = persisted.RefreshToken;
                }
            }
            catch (Exception exception) when (
                exception is IOException
                    or UnauthorizedAccessException
                    or InvalidOperationException)
            {
                _logger.LogWarning(exception, "Core refresh credential could not be read before local reset.");
            }

            _refreshTokenStore.Delete();
            return refreshToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    private string? LoadPersistedUnlocked()
    {
        try
        {
            _installationId = _installationIdStore.GetOrCreate();
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(exception, "Core installation identifier is unavailable for customer {CustomerId}.", _customerId);
            return "Core installation identifier is unavailable.";
        }

        CoreAuthPersistedRefresh? persisted;
        try
        {
            persisted = _refreshTokenStore.Read();
        }
        catch (InvalidOperationException exception)
        {
            // Fail closed: provisioning would overwrite a credential or block that cannot be inspected.
            _logger.LogError(exception, "Stored clinic credentials for customer {CustomerId} could not be read.", _customerId);
            return "Stored clinic credentials could not be read.";
        }

        _loaded = true;
        if (persisted is null)
        {
            return null;
        }

        if (persisted.CustomerId != _customerId)
        {
            _logger.LogWarning(
                "Stored clinic credentials belong to a different customer and are ignored for customer {CustomerId}.",
                _customerId);
            return null;
        }

        if (!persisted.IsLegacy && persisted.IsBlocked)
        {
            _blockedReason = string.IsNullOrWhiteSpace(persisted.BlockedReason)
                ? CoreAuthPersistedRefresh.BlockedState
                : persisted.BlockedReason;
            return null;
        }

        if (!string.Equals(persisted.ProductId, _productId, StringComparison.Ordinal))
        {
            _logger.LogWarning(
                "Stored clinic credentials belong to a different product and are ignored for customer {CustomerId}.",
                _customerId);
            return null;
        }

        if (persisted.IsLegacy)
        {
            if (!IsOpaqueRefreshToken(persisted.RefreshToken))
            {
                _logger.LogInformation(
                    "Stored clinic refresh credential for customer {CustomerId} predates opaque Core refresh credentials. A new Core session will be provisioned.",
                    _customerId);
                return null;
            }

            _logger.LogInformation(
                "Migrating stored clinic credentials for customer {CustomerId} to format {FormatVersion}.",
                _customerId,
                CoreAuthPersistedRefresh.CurrentFormatVersion);
            _refreshToken = persisted.RefreshToken;
            _sessionInstallationId = null;
            _persistPending = true;
            return null;
        }

        if (IsOpaqueRefreshToken(persisted.RefreshToken))
        {
            _refreshToken = persisted.RefreshToken;
            _sessionInstallationId = persisted.InstallationId;
        }

        return null;
    }

    private async Task<CoreAuthTokenResult> EnsureAccessTokenUnlockedAsync(CancellationToken cancellationToken)
    {
        RetryPendingPersist();
        if (_blockedReason is not null)
        {
            return BlockedFailure();
        }

        var now = _time.GetUtcNow();
        var usable = HasUsableAccessToken(now);
        if (usable && now < _refreshDueAt && !NeedsRebind())
        {
            return Success();
        }

        if (IsInBackoff(now))
        {
            return usable ? Success() : RetryPendingFailure();
        }

        if (usable && now < _refreshDueAt)
        {
            await RebindUnlockedAsync(cancellationToken);
            return _blockedReason is null ? Success() : BlockedFailure();
        }

        var renewed = await RenewUnlockedAsync(cancellationToken);
        if (renewed.Succeeded)
        {
            return Success();
        }

        if (usable && renewed.Kind is CoreAuthFailureKind.Transient or CoreAuthFailureKind.Rejected)
        {
            _logger.LogWarning(
                "Proactive clinic token refresh failed for customer {CustomerId}. Continuing with the current access token. {ErrorMessage}",
                _customerId,
                renewed.ErrorMessage);
            return Success();
        }

        return CoreAuthTokenResult.Failure(renewed.ErrorMessage);
    }

    /// <summary>Refreshes the session, or provisions a new one only when none exists or it expired naturally.</summary>
    private async Task<AuthOutcome> RenewUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_refreshToken))
        {
            var refreshed = await RefreshUnlockedAsync(_refreshToken, cancellationToken);
            if (refreshed.Succeeded)
            {
                if (NeedsRebind())
                {
                    await RebindUnlockedAsync(cancellationToken);
                }

                return _blockedReason is null ? refreshed : AuthOutcome.Blocked(BlockedMessage);
            }

            if (refreshed.Kind != CoreAuthFailureKind.Expired)
            {
                return refreshed;
            }

            _logger.LogInformation(
                "Core session for customer {CustomerId} expired. Provisioning a new session.",
                _customerId);
            _refreshToken = null;
            _sessionInstallationId = null;
        }

        return await ProvisionUnlockedAsync(cancellationToken);
    }

    private async Task<AuthOutcome> RefreshUnlockedAsync(string refreshToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = _time.GetUtcNow();
        ClinicHttpResult<RefreshResponse> result;
        // Single-use refresh rotation must not be aborted mid-flight by a caller's short slice timer
        // (e.g. historical photo sync), or the rotated token would be lost and trigger reuse detection.
        using var refreshBudget = new CancellationTokenSource(RefreshCompletionTimeout);
        try
        {
            result = await _authApi.RefreshAsync(refreshToken, refreshBudget.Token);
        }
        catch (Exception exception) when (IsTransportFailure(exception, CancellationToken.None))
        {
            return TransientFailure(now, "Clinic token refresh", exception);
        }

        if (_invalidated)
        {
            return AuthOutcome.Blocked(InvalidatedMessage);
        }

        if (result.Succeeded && result.Data is { } data && HasCredentials(data.AccessToken, data.RefreshToken))
        {
            ApplySession(data.AccessToken, data.RefreshToken, data.ExpiresAt, result.ServerDate, _sessionInstallationId);
            PersistActive();
            return AuthOutcome.Success();
        }

        return HandleFailure(now, "Clinic token refresh", result.StatusCode, result.ErrorCodes, result.ErrorMessage);
    }

    private async Task<AuthOutcome> ProvisionUnlockedAsync(CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        ClinicHttpResult<VerifyCustomerResponse> result;
        try
        {
            result = await _authApi.VerifyCustomerAsync(
                _customerId!.Value,
                _productId!,
                _installationId!,
                _clinicApiKey,
                cancellationToken);
        }
        catch (Exception exception) when (IsTransportFailure(exception, cancellationToken))
        {
            return TransientFailure(now, "Clinic provisioning", exception);
        }

        if (_invalidated)
        {
            return AuthOutcome.Blocked(InvalidatedMessage);
        }

        if (result.Succeeded && result.Data is { } data && HasCredentials(data.AccessToken, data.RefreshToken))
        {
            if (!Guid.TryParse(data.CustomerId, out var issuedCustomerId) || issuedCustomerId != _customerId)
            {
                RecordFailure(now);
                _logger.LogError(
                    "Clinic provisioning for customer {CustomerId} returned a session for a different customer. The session was discarded.",
                    _customerId);
                return AuthOutcome.Failure(CoreAuthFailureKind.Rejected, "Clinic provisioning returned a session for a different customer.");
            }

            ApplySession(data.AccessToken, data.RefreshToken, data.ExpiresAt, result.ServerDate, _installationId);
            PersistActive();
            return AuthOutcome.Success();
        }

        // A missing provisioning key cannot recover without operator action, like a rejected one.
        if (result.ErrorCodes.Contains(CoreAuthErrorCodes.AuthenticationRequired, StringComparer.Ordinal))
        {
            Block(CoreAuthErrorCodes.AuthenticationRequired);
            return AuthOutcome.Blocked(BlockedMessage);
        }

        return HandleFailure(now, "Clinic provisioning", result.StatusCode, result.ErrorCodes, result.ErrorMessage);
    }

    /// <summary>
    /// Replaces a session that is not bound to this installation (migrated legacy credential) with a bound one.
    /// Failures keep the working unbound session.
    /// </summary>
    private async Task RebindUnlockedAsync(CancellationToken cancellationToken)
    {
        var unboundAccessToken = _accessToken;
        var unboundRefreshToken = _refreshToken;
        var unboundAccessExpiresAt = _accessExpiresAt;
        var unboundRefreshDueAt = _refreshDueAt;
        var unboundSessionInstallationId = _sessionInstallationId;

        var provisioned = await ProvisionUnlockedAsync(cancellationToken);
        if (!provisioned.Succeeded)
        {
            if (!_invalidated)
            {
                _blockedReason = null;
                _accessToken = unboundAccessToken;
                _refreshToken = unboundRefreshToken;
                _accessExpiresAt = unboundAccessExpiresAt;
                _refreshDueAt = unboundRefreshDueAt;
                _sessionInstallationId = unboundSessionInstallationId;
                PersistActive();
                _logger.LogWarning(
                    "Core session for customer {CustomerId} could not be bound to this installation yet; keeping working unbound session. {ErrorMessage}",
                    _customerId,
                    provisioned.ErrorMessage);
            }

            return;
        }

        _logger.LogInformation("Core session for customer {CustomerId} is now bound to this installation.", _customerId);
        if (string.IsNullOrWhiteSpace(unboundRefreshToken))
        {
            return;
        }

        try
        {
            if (!await _authApi.RevokeAsync(unboundRefreshToken, cancellationToken))
            {
                _logger.LogWarning("Previous Core session for customer {CustomerId} could not be revoked.", _customerId);
            }
        }
        catch (Exception exception) when (IsTransportFailure(exception, cancellationToken))
        {
            _logger.LogWarning(exception, "Previous Core session for customer {CustomerId} could not be revoked.", _customerId);
        }
    }

    private AuthOutcome HandleFailure(
        DateTimeOffset now,
        string operation,
        int statusCode,
        IReadOnlyList<string> errorCodes,
        string? errorMessage)
    {
        var kind = CoreAuthFailureClassifier.Classify(statusCode, errorCodes);
        var code = CoreAuthFailureClassifier.PrimaryCode(errorCodes);
        var message = errorMessage ?? $"{operation} failed.";

        switch (kind)
        {
            case CoreAuthFailureKind.Terminal:
                Block(code!);
                return AuthOutcome.Blocked(BlockedMessage);

            case CoreAuthFailureKind.Expired:
                return AuthOutcome.Failure(kind, message);

            case CoreAuthFailureKind.Transient:
                RecordFailure(now);
                _logger.LogWarning(
                    "{Operation} for customer {CustomerId} failed temporarily (HTTP {StatusCode}, {ErrorCode}). Stored credentials are kept; retrying after {RetryNotBefore}.",
                    operation,
                    _customerId,
                    statusCode,
                    code ?? "no error code",
                    _retryNotBefore);
                return AuthOutcome.Failure(kind, message);

            default:
                RecordFailure(now);
                _logger.LogWarning(
                    "{Operation} for customer {CustomerId} was rejected (HTTP {StatusCode}, {ErrorCode}). Retrying after {RetryNotBefore}.",
                    operation,
                    _customerId,
                    statusCode,
                    code ?? "no error code",
                    _retryNotBefore);
                return AuthOutcome.Failure(CoreAuthFailureKind.Rejected, message);
        }
    }

    private AuthOutcome TransientFailure(DateTimeOffset now, string operation, Exception exception)
    {
        RecordFailure(now);
        _logger.LogWarning(
            exception,
            "{Operation} for customer {CustomerId} could not reach the Clinic API. Stored credentials are kept; retrying after {RetryNotBefore}.",
            operation,
            _customerId,
            _retryNotBefore);
        return AuthOutcome.Failure(CoreAuthFailureKind.Transient, $"{operation} could not reach the Clinic API.");
    }

    private void ApplySession(
        string accessToken,
        string refreshToken,
        DateTimeOffset expiresAt,
        DateTimeOffset? serverDate,
        string? sessionInstallationId)
    {
        var receivedAt = _time.GetUtcNow();

        // Measure the lifetime on the server clock so local clock drift cannot shorten or extend it.
        var lifetime = expiresAt - (serverDate ?? receivedAt);
        if (lifetime < MinimumAccessLifetime)
        {
            _logger.LogWarning(
                "Clinic access token for customer {CustomerId} has a lifetime of {Lifetime}; using {MinimumLifetime}.",
                _customerId,
                lifetime,
                MinimumAccessLifetime);
            lifetime = MinimumAccessLifetime;
        }

        var skew = TimeSpan.FromTicks(Math.Min(MaximumExpirySkew.Ticks, lifetime.Ticks / 10));
        _accessToken = accessToken;
        _refreshToken = refreshToken;
        _sessionInstallationId = sessionInstallationId;
        _accessExpiresAt = receivedAt + lifetime - skew;
        _refreshDueAt = receivedAt + lifetime * RefreshAtLifetimeFraction;
        _renewedAfterRejectionToken = null;
        _consecutiveFailures = 0;
        _retryNotBefore = null;
    }

    private void PersistActive()
    {
        if (_invalidated || string.IsNullOrWhiteSpace(_refreshToken))
        {
            return;
        }

        try
        {
            _refreshTokenStore.Write(new CoreAuthPersistedRefresh
            {
                FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
                RefreshToken = _refreshToken,
                CustomerId = _customerId!.Value,
                ProductId = _productId!,
                InstallationId = _sessionInstallationId,
                State = CoreAuthPersistedRefresh.ActiveState,
                UpdatedAt = _time.GetUtcNow(),
            });
            _persistPending = false;
        }
        catch (InvalidOperationException exception)
        {
            // The rotated credential stays in memory; losing it on restart would trigger reuse detection.
            _persistPending = true;
            _logger.LogError(exception, "Clinic credentials for customer {CustomerId} could not be persisted. Will retry.", _customerId);
        }
    }

    private void Block(string reason)
    {
        _blockedReason = reason;
        _accessToken = null;
        _refreshToken = null;
        _accessExpiresAt = null;
        _refreshDueAt = null;
        _logger.LogError(
            "Clinic authentication for customer {CustomerId} is blocked ({Reason}). Automatic provisioning is disabled until the tenant is re-authorized in the Manager.",
            _customerId,
            reason);
        PersistBlocked();
    }

    private void PersistBlocked()
    {
        if (_invalidated)
        {
            return;
        }

        try
        {
            _refreshTokenStore.Write(new CoreAuthPersistedRefresh
            {
                FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
                CustomerId = _customerId!.Value,
                ProductId = _productId!,
                State = CoreAuthPersistedRefresh.BlockedState,
                BlockedReason = _blockedReason,
                UpdatedAt = _time.GetUtcNow(),
            });
            _persistPending = false;
        }
        catch (InvalidOperationException exception)
        {
            _persistPending = true;
            _logger.LogError(exception, "Blocked clinic authentication state for customer {CustomerId} could not be persisted. Will retry.", _customerId);
        }
    }

    private void RetryPendingPersist()
    {
        if (!_persistPending)
        {
            return;
        }

        if (_blockedReason is not null)
        {
            PersistBlocked();
        }
        else
        {
            PersistActive();
        }
    }

    private void RecordFailure(DateTimeOffset now)
    {
        _consecutiveFailures++;
        var delayTicks = InitialRetryDelay.Ticks * Math.Pow(2, Math.Min(_consecutiveFailures - 1, 16));
        _retryNotBefore = now + TimeSpan.FromTicks((long)Math.Min(delayTicks, MaximumRetryDelay.Ticks));
    }

    private void ClearMemory()
    {
        _customerId = null;
        _productId = null;
        _loaded = false;
        _installationId = null;
        _accessToken = null;
        _refreshToken = null;
        _sessionInstallationId = null;
        _refreshDueAt = null;
        _accessExpiresAt = null;
        _renewedAfterRejectionToken = null;
        _blockedReason = null;
        _consecutiveFailures = 0;
        _retryNotBefore = null;
        _persistPending = false;
    }

    private bool NeedsRebind() =>
        !string.IsNullOrWhiteSpace(_refreshToken)
        && !string.Equals(_sessionInstallationId, _installationId, StringComparison.Ordinal);

    private bool HasUsableAccessToken(DateTimeOffset now) =>
        !string.IsNullOrWhiteSpace(_accessToken)
        && _accessExpiresAt is { } expiresAt
        && now < expiresAt;

    private bool IsInBackoff(DateTimeOffset now) => _retryNotBefore is { } notBefore && now < notBefore;

    private CoreAuthTokenResult Success() => CoreAuthTokenResult.Success(_accessToken!, _customerId!.Value);

    private string BlockedMessage =>
        $"Clinic authentication is blocked ({_blockedReason}). Re-authorize the tenant in the Manager.";

    private CoreAuthTokenResult BlockedFailure() => CoreAuthTokenResult.Failure(BlockedMessage);

    private static bool HasCredentials(string? accessToken, string? refreshToken) =>
        !string.IsNullOrWhiteSpace(accessToken) && !string.IsNullOrWhiteSpace(refreshToken);

    private CoreAuthTokenResult RetryPendingFailure() =>
        CoreAuthTokenResult.Failure(
            $"Clinic authentication is unavailable after a previous failure. Next attempt after {_retryNotBefore:O}.");

    private static bool IsTransportFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    /// <summary>Core refresh credentials are Base64Url strings; legacy refresh JWTs contain dots and are rejected.</summary>
    internal static bool IsOpaqueRefreshToken(string? value) =>
        value is { Length: >= MinimumOpaqueRefreshTokenLength and <= MaximumOpaqueRefreshTokenLength }
        && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    private sealed record AuthOutcome(bool Succeeded, CoreAuthFailureKind? Kind, string ErrorMessage)
    {
        public static AuthOutcome Success() => new(true, null, string.Empty);

        public static AuthOutcome Failure(CoreAuthFailureKind kind, string errorMessage) => new(false, kind, errorMessage);

        public static AuthOutcome Blocked(string errorMessage) => new(false, CoreAuthFailureKind.Terminal, errorMessage);
    }
}
