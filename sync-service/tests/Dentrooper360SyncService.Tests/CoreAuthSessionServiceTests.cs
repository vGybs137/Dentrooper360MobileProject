using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CoreAuthSessionServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-11-03T12:00:00Z");
    private const string ProductId = "dentrooper360";
    private const string InstallationId = "0f8fad5b-d9cb-469f-a165-70867728950e";
    private const string LegacyRefreshJwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJsZWdhY3kifQ.c2lnbmF0dXJl";

    [Fact]
    public async Task Establish_provisions_with_installation_id_and_persists_versioned_record()
    {
        var harness = new Harness();

        var result = await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(harness.Service.HasSession);
        Assert.Equal([InstallationId], harness.Api.VerifyInstallationIds);
        Assert.Equal(["tenant-key"], harness.Api.VerifyApiKeys);
        Assert.Equal(0, harness.Api.RefreshCount);

        var record = harness.Store.Current!;
        Assert.Equal(CoreAuthPersistedRefresh.CurrentFormatVersion, record.FormatVersion);
        Assert.Equal(CoreAuthPersistedRefresh.ActiveState, record.State);
        Assert.Equal(Opaque("v1"), record.RefreshToken);
        Assert.Equal(InstallationId, record.InstallationId);
        Assert.Equal(CustomerId, record.CustomerId);

        var token = await harness.Service.GetAccessTokenAsync(CancellationToken.None);
        Assert.Equal("access-v1", token.AccessToken);
        Assert.Equal(CustomerId, token.CustomerId);
    }

    [Fact]
    public async Task Establish_refreshes_stored_opaque_credential_without_provisioning()
    {
        var harness = new Harness();
        harness.Store.Current = ActiveRecord(Opaque("stored"));

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Empty(harness.Api.VerifyInstallationIds);
        Assert.Equal([Opaque("stored")], harness.Api.RefreshTokens);
        Assert.Equal(Opaque("r1"), harness.Store.Current!.RefreshToken);
        Assert.Equal(InstallationId, harness.Store.Current.InstallationId);
    }

    [Fact]
    public async Task Access_token_is_reused_until_eighty_percent_of_its_server_lifetime()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        harness.Time.UtcNowValue = Start.AddMinutes(47);
        Assert.Equal("access-v1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);
        Assert.Equal(0, harness.Api.RefreshCount);

        harness.Time.UtcNowValue = Start.AddMinutes(49);
        Assert.Equal("access-r1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);
        Assert.Equal(1, harness.Api.RefreshCount);
    }

    [Fact]
    public async Task Schedule_measures_lifetime_on_the_server_clock()
    {
        // Local clock is one hour ahead of the server: expires_at is "now" locally but 60 minutes away on the server.
        var harness = new Harness();
        harness.Api.ServerDate = Start.AddHours(-1);

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        harness.Time.UtcNowValue = Start.AddMinutes(47);
        Assert.Equal("access-v1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);
        Assert.Equal(0, harness.Api.RefreshCount);
    }

    [Fact]
    public async Task Parallel_requests_share_a_single_refresh()
    {
        var refreshStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRefresh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        harness.Api.OnRefresh = async () =>
        {
            refreshStarted.TrySetResult();
            await releaseRefresh.Task;
        };
        harness.Time.UtcNowValue = Start.AddMinutes(59);

        var first = harness.Service.GetAccessTokenAsync(CancellationToken.None);
        await refreshStarted.Task;
        var second = harness.Service.GetAccessTokenAsync(CancellationToken.None);
        releaseRefresh.TrySetResult();

        var results = await Task.WhenAll(first, second);

        Assert.All(results, result => Assert.Equal("access-r1", result.AccessToken));
        Assert.Equal(1, harness.Api.RefreshCount);
    }

    [Fact]
    public async Task Concurrent_rejections_of_the_same_token_rotate_once()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        string[] codes = [CoreAuthErrorCodes.AccessTokenExpired];

        var results = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ =>
                harness.Service.RenewAfterRejectionAsync("access-v1", codes, CancellationToken.None)));

        Assert.All(results, result => Assert.Equal("access-r1", result.AccessToken));
        Assert.Equal(1, harness.Api.RefreshCount);
        Assert.Single(harness.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Naturally_expired_refresh_credential_is_reprovisioned()
    {
        var harness = new Harness();
        harness.Store.Current = ActiveRecord(Opaque("stored"));
        harness.Api.RefreshFailure = (401, CoreAuthErrorCodes.RefreshTokenExpired);

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal(1, harness.Api.RefreshCount);
        Assert.Equal([InstallationId], harness.Api.VerifyInstallationIds);
        Assert.Equal(Opaque("v1"), harness.Store.Current!.RefreshToken);
    }

    [Fact]
    public async Task Expired_session_on_a_sync_request_is_reprovisioned_without_refresh()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        var renewed = await harness.Service.RenewAfterRejectionAsync(
            "access-v1",
            [CoreAuthErrorCodes.SessionExpired],
            CancellationToken.None);

        Assert.Equal("access-v2", renewed.AccessToken);
        Assert.Equal(0, harness.Api.RefreshCount);
        Assert.Equal(2, harness.Api.VerifyInstallationIds.Count);
    }

    [Theory]
    [InlineData(CoreAuthErrorCodes.SessionRevoked)]
    [InlineData(CoreAuthErrorCodes.RefreshTokenReuseDetected)]
    [InlineData(CoreAuthErrorCodes.InvalidRefreshToken)]
    public async Task Terminal_refresh_failure_blocks_without_reprovisioning_and_survives_restart(string code)
    {
        var harness = new Harness();
        harness.Store.Current = ActiveRecord(Opaque("stored"));
        harness.Api.RefreshFailure = (401, code);

        var result = await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains(code, result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(harness.Api.VerifyInstallationIds);
        AssertBlocked(harness.Store.Current, code);

        harness.Time.UtcNowValue = Start.AddDays(1);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        var restarted = harness.Restart();
        Assert.False((await restarted.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(1, restarted.Api.RefreshCount + harness.Api.RefreshCount);
        Assert.Empty(restarted.Api.VerifyInstallationIds);
    }

    [Theory]
    [InlineData(403, CoreAuthErrorCodes.CustomerInvalid)]
    [InlineData(401, CoreAuthErrorCodes.InvalidApiKey)]
    [InlineData(401, CoreAuthErrorCodes.AuthenticationRequired)]
    public async Task Rejected_provisioning_is_persisted_as_a_block(int status, string code)
    {
        var harness = new Harness();
        harness.Api.VerifyFailure = (status, code);

        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        AssertBlocked(harness.Store.Current, code);

        var restarted = harness.Restart();
        Assert.False((await restarted.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Single(harness.Api.VerifyInstallationIds);
        Assert.Empty(restarted.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Revoked_session_on_a_sync_request_blocks_without_refresh_or_reprovisioning()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        var renewed = await harness.Service.RenewAfterRejectionAsync(
            "access-v1",
            [CoreAuthErrorCodes.SessionRevoked],
            CancellationToken.None);

        Assert.False(renewed.Succeeded);
        Assert.False(harness.Service.HasSession);
        Assert.Equal(0, harness.Api.RefreshCount);
        Assert.Single(harness.Api.VerifyInstallationIds);
        AssertBlocked(harness.Store.Current, CoreAuthErrorCodes.SessionRevoked);
        Assert.False((await harness.Service.GetAccessTokenAsync(CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task Renewed_token_rejected_again_backs_off_instead_of_looping()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        string[] codes = [CoreAuthErrorCodes.InvalidAccessToken];

        var first = await harness.Service.RenewAfterRejectionAsync("access-v1", codes, CancellationToken.None);
        var second = await harness.Service.RenewAfterRejectionAsync(first.AccessToken!, codes, CancellationToken.None);
        var third = await harness.Service.RenewAfterRejectionAsync(first.AccessToken!, codes, CancellationToken.None);

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.False(third.Succeeded);
        Assert.Equal(1, harness.Api.RefreshCount);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(503, null)]
    [InlineData(429, null)]
    [InlineData(502, null)]
    public async Task Network_and_server_failures_keep_credentials_and_back_off(int status, string? code)
    {
        var harness = new Harness();
        harness.Store.Current = ActiveRecord(Opaque("stored"));
        harness.Api.RefreshFailure = (status, code);

        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(Opaque("stored"), harness.Store.Current!.RefreshToken);
        Assert.Empty(harness.Api.VerifyInstallationIds);

        harness.Time.UtcNowValue = Start.AddSeconds(29);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(1, harness.Api.RefreshCount);

        harness.Time.UtcNowValue = Start.AddSeconds(31);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(2, harness.Api.RefreshCount);

        harness.Time.UtcNowValue = Start.AddSeconds(31 + 59);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(2, harness.Api.RefreshCount);

        harness.Api.RefreshFailure = null;
        harness.Time.UtcNowValue = Start.AddSeconds(31 + 61);
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal([Opaque("stored"), Opaque("stored"), Opaque("stored")], harness.Api.RefreshTokens);
        Assert.Empty(harness.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Transport_exceptions_and_timeouts_are_transient()
    {
        var harness = new Harness();
        harness.Store.Current = ActiveRecord(Opaque("stored"));
        harness.Api.RefreshException = new TaskCanceledException("timeout");

        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        harness.Api.RefreshException = new HttpRequestException("offline");
        harness.Time.UtcNowValue = Start.AddMinutes(1);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal(Opaque("stored"), harness.Store.Current!.RefreshToken);
        Assert.Equal(CoreAuthPersistedRefresh.ActiveState, harness.Store.Current.State);
        Assert.Empty(harness.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Crm_unavailability_during_provisioning_is_retryable()
    {
        var harness = new Harness();
        harness.Api.VerifyFailure = (503, CoreAuthErrorCodes.CustomerValidationUnavailable);

        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Null(harness.Store.Current);

        harness.Api.VerifyFailure = null;
        harness.Time.UtcNowValue = Start.AddMinutes(1);
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task Proactive_refresh_failure_keeps_using_the_current_token()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        harness.Api.RefreshFailure = (503, null);
        harness.Time.UtcNowValue = Start.AddMinutes(50);

        var token = await harness.Service.GetAccessTokenAsync(CancellationToken.None);

        Assert.Equal("access-v1", token.AccessToken);
        Assert.Equal(1, harness.Api.RefreshCount);
        Assert.Equal(Opaque("v1"), harness.Store.Current!.RefreshToken);
    }

    [Fact]
    public async Task Expired_token_with_unreachable_server_fails_but_keeps_credentials()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        harness.Api.RefreshFailure = (0, null);
        harness.Time.UtcNowValue = Start.AddMinutes(59);

        var token = await harness.Service.GetAccessTokenAsync(CancellationToken.None);

        Assert.False(token.Succeeded);
        Assert.Equal(Opaque("v1"), harness.Store.Current!.RefreshToken);
        Assert.Single(harness.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Restart_resumes_from_the_persisted_rotated_credential()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        harness.Time.UtcNowValue = Start.AddMinutes(50);
        Assert.Equal("access-r1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);

        var restarted = harness.Restart();
        Assert.True((await restarted.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal([Opaque("r1")], restarted.Api.RefreshTokens);
        Assert.Empty(restarted.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Legacy_refresh_jwt_is_replaced_by_a_new_installation_bound_session()
    {
        var harness = new Harness();
        harness.Store.Current = LegacyRecord(LegacyRefreshJwt);

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal(0, harness.Api.RefreshCount);
        Assert.Equal([InstallationId], harness.Api.VerifyInstallationIds);
        Assert.Equal(CoreAuthPersistedRefresh.CurrentFormatVersion, harness.Store.Current!.FormatVersion);
        Assert.Equal(InstallationId, harness.Store.Current.InstallationId);
    }

    [Fact]
    public async Task Legacy_refresh_jwt_is_left_untouched_when_provisioning_is_unavailable()
    {
        var harness = new Harness();
        harness.Store.Current = LegacyRecord(LegacyRefreshJwt);
        harness.Api.VerifyFailure = (503, CoreAuthErrorCodes.CustomerValidationUnavailable);

        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal(LegacyRefreshJwt, harness.Store.Current!.RefreshToken);
        Assert.True(harness.Store.Current.IsLegacy);
        Assert.Equal(0, harness.Store.WriteCount);
    }

    [Fact]
    public async Task Legacy_opaque_credential_is_refreshed_then_rebound_to_the_installation()
    {
        var harness = new Harness();
        harness.Store.Current = LegacyRecord(Opaque("legacy"));

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal([Opaque("legacy")], harness.Api.RefreshTokens);
        Assert.Equal([InstallationId], harness.Api.VerifyInstallationIds);
        Assert.Equal([Opaque("r1")], harness.Api.RevokedTokens);
        Assert.Equal(Opaque("v1"), harness.Store.Current!.RefreshToken);
        Assert.Equal(InstallationId, harness.Store.Current.InstallationId);
        Assert.Equal("access-v1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);
    }

    [Fact]
    public async Task Failed_rebind_keeps_the_working_unbound_session_and_retries_later()
    {
        var harness = new Harness();
        harness.Store.Current = LegacyRecord(Opaque("legacy"));
        harness.Api.VerifyFailure = (503, CoreAuthErrorCodes.CustomerValidationUnavailable);

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal("access-r1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);
        Assert.Equal(Opaque("r1"), harness.Store.Current!.RefreshToken);
        Assert.Null(harness.Store.Current.InstallationId);
        Assert.Equal(CoreAuthPersistedRefresh.CurrentFormatVersion, harness.Store.Current.FormatVersion);

        harness.Api.VerifyFailure = null;
        harness.Time.UtcNowValue = Start.AddMinutes(1);
        Assert.Equal("access-v1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);
        Assert.Equal(InstallationId, harness.Store.Current!.InstallationId);
        Assert.Equal([Opaque("r1")], harness.Api.RevokedTokens);
    }

    [Fact]
    public async Task Unreadable_credential_store_fails_closed()
    {
        var harness = new Harness();
        harness.Store.ReadFailure = new InvalidOperationException("The clinic core refresh token could not be read.");

        var result = await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Empty(harness.Api.VerifyInstallationIds);
        Assert.Equal(0, harness.Api.RefreshCount);
        Assert.Equal(0, harness.Store.WriteCount);
    }

    [Fact]
    public async Task Persist_failure_keeps_the_rotated_credential_and_retries_the_write()
    {
        var harness = new Harness();
        harness.Store.Current = ActiveRecord(Opaque("stored"));
        harness.Store.WriteFailure = new InvalidOperationException("disk full");

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(Opaque("stored"), harness.Store.Current!.RefreshToken);

        harness.Store.WriteFailure = null;
        Assert.Equal("access-r1", (await harness.Service.GetAccessTokenAsync(CancellationToken.None)).AccessToken);

        Assert.Equal(Opaque("r1"), harness.Store.Current!.RefreshToken);
        Assert.Equal(1, harness.Api.RefreshCount);
    }

    [Fact]
    public async Task Stored_credential_of_another_customer_is_not_used()
    {
        var harness = new Harness();
        harness.Store.Current = new CoreAuthPersistedRefresh
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            RefreshToken = Opaque("other"),
            CustomerId = Guid.Parse("0b9c2d4e-1111-4a2b-8c3d-5e6f7a8b9c0d"),
            ProductId = ProductId,
            InstallationId = InstallationId,
            State = CoreAuthPersistedRefresh.ActiveState,
        };

        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal(0, harness.Api.RefreshCount);
        Assert.Equal(CustomerId, harness.Store.Current!.CustomerId);
    }

    [Fact]
    public async Task Provisioned_session_for_another_customer_is_discarded()
    {
        var harness = new Harness();
        harness.Api.IssuedCustomerId = Guid.Parse("0b9c2d4e-1111-4a2b-8c3d-5e6f7a8b9c0d");

        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.False(harness.Service.HasSession);
        Assert.Null(harness.Store.Current);
    }

    [Fact]
    public async Task Invalidate_clears_memory_and_persisted_credential()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        harness.Service.Invalidate();

        Assert.False(harness.Service.HasSession);
        Assert.Null(harness.Store.Current);
        Assert.False((await harness.Service.GetAccessTokenAsync(CancellationToken.None)).Succeeded);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Single(harness.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Invalidate_during_an_in_flight_refresh_does_not_persist_the_result()
    {
        var refreshStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRefresh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        harness.Api.OnRefresh = async () =>
        {
            refreshStarted.TrySetResult();
            await releaseRefresh.Task;
        };
        harness.Time.UtcNowValue = Start.AddMinutes(59);

        var pending = harness.Service.GetAccessTokenAsync(CancellationToken.None);
        await refreshStarted.Task;
        var invalidation = Task.Run(harness.Service.Invalidate);
        SpinWait.SpinUntil(() => !harness.Service.HasSession, TimeSpan.FromSeconds(5));
        var writesBeforeRelease = harness.Store.WriteCount;
        releaseRefresh.TrySetResult();

        var token = await pending;
        await invalidation;

        Assert.False(token.Succeeded);
        Assert.Equal(writesBeforeRelease, harness.Store.WriteCount);
        Assert.Null(harness.Store.Current);
    }

    [Fact]
    public async Task Blocked_persisted_state_cannot_be_bypassed_by_changing_product_id_and_has_session_reflects_expiry()
    {
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.True(harness.Service.HasSession);

        harness.Time.UtcNowValue = Start.AddMinutes(59);
        Assert.False(harness.Service.HasSession);

        harness.Api.RefreshFailure = (401, CoreAuthErrorCodes.RefreshTokenReuseDetected);
        Assert.False((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        AssertBlocked(harness.Store.Current, CoreAuthErrorCodes.RefreshTokenReuseDetected);

        var restartedWithDifferentProduct = harness.Restart();
        var result = await restartedWithDifferentProduct.Service.EstablishAsync(
            CustomerId,
            "dentrooper360-renamed",
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains(CoreAuthErrorCodes.RefreshTokenReuseDetected, result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(restartedWithDifferentProduct.Api.VerifyInstallationIds);
    }

    [Fact]
    public async Task Legacy_rebind_terminal_provisioning_failure_preserves_working_unbound_session()
    {
        var harness = new Harness();
        harness.Store.Current = LegacyRecord(Opaque("legacy-unbound"));
        harness.Api.VerifyFailure = (401, CoreAuthErrorCodes.InvalidApiKey);

        var established = await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.True(established.Succeeded);
        Assert.True(harness.Service.HasSession);
        var token = await harness.Service.GetAccessTokenAsync(CancellationToken.None);
        Assert.True(token.Succeeded);
        Assert.Equal("access-r1", token.AccessToken);
        Assert.NotNull(harness.Store.Current);
        Assert.False(harness.Store.Current!.IsBlocked);
        Assert.Equal(Opaque("r1"), harness.Store.Current.RefreshToken);
    }

    [Fact]
    public async Task Short_lived_caller_cancellation_mid_refresh_does_not_abort_single_use_token_rotation()
    {
        var refreshEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRefresh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = new Harness();
        Assert.True((await harness.Service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        harness.Time.UtcNowValue = Start.AddMinutes(59);
        harness.Api.OnRefresh = async () =>
        {
            refreshEntered.TrySetResult();
            await releaseRefresh.Task;
        };

        using var callerSlice = new CancellationTokenSource();
        var pending = harness.Service.GetAccessTokenAsync(callerSlice.Token);
        await refreshEntered.Task;
        callerSlice.Cancel();
        releaseRefresh.TrySetResult();

        var rotated = await pending;
        Assert.True(rotated.Succeeded);
        Assert.Equal("access-r1", rotated.AccessToken);
        Assert.Equal(Opaque("r1"), harness.Store.Current!.RefreshToken);
    }

    [Theory]
    [InlineData(LegacyRefreshJwt, false)]
    [InlineData("short", false)]
    [InlineData("contains+plus/slash=AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", false)]
    [InlineData("AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_AbCdEf", true)]
    public void Opaque_refresh_credentials_are_base64url(string value, bool expected) =>
        Assert.Equal(expected, CoreAuthSessionService.IsOpaqueRefreshToken(value));

    private static void AssertBlocked(CoreAuthPersistedRefresh? record, string reason)
    {
        Assert.NotNull(record);
        Assert.True(record!.IsBlocked);
        Assert.Equal(reason, record.BlockedReason);
        Assert.Null(record.RefreshToken);
    }

    private static string Opaque(string seed) => $"rt_{seed}_".PadRight(48, 'A');

    private static CoreAuthPersistedRefresh ActiveRecord(string refreshToken) =>
        new()
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            RefreshToken = refreshToken,
            CustomerId = CustomerId,
            ProductId = ProductId,
            InstallationId = InstallationId,
            State = CoreAuthPersistedRefresh.ActiveState,
        };

    private static CoreAuthPersistedRefresh LegacyRecord(string refreshToken) =>
        new()
        {
            RefreshToken = refreshToken,
            CustomerId = CustomerId,
            ProductId = ProductId,
        };

    private sealed class Harness
    {
        public Harness()
            : this(new InMemoryRefreshTokenStore(), new MutableTimeProvider(Start))
        {
        }

        private Harness(InMemoryRefreshTokenStore store, MutableTimeProvider time)
        {
            Store = store;
            Time = time;
            Api = new FakeCoreAuthApi(time);
            Service = new CoreAuthSessionService(
                Api,
                Store,
                new FixedInstallationIdStore(),
                NullLogger<CoreAuthSessionService>.Instance,
                Time,
                "tenant-key");
        }

        public InMemoryRefreshTokenStore Store { get; }

        public MutableTimeProvider Time { get; }

        public FakeCoreAuthApi Api { get; }

        public CoreAuthSessionService Service { get; }

        /// <summary>Simulates a service restart: new session and API state over the same persisted store.</summary>
        public Harness Restart() => new(Store, Time);
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNowValue { get; set; } = utcNow;

        public override DateTimeOffset GetUtcNow() => UtcNowValue;
    }

    private sealed class FixedInstallationIdStore : ICoreInstallationIdStore
    {
        public string GetOrCreate() => InstallationId;
    }

    private sealed class InMemoryRefreshTokenStore : ICoreAuthRefreshTokenStore
    {
        public CoreAuthPersistedRefresh? Current { get; set; }

        public Exception? ReadFailure { get; set; }

        public Exception? WriteFailure { get; set; }

        public int WriteCount { get; private set; }

        public CoreAuthPersistedRefresh? Read() => ReadFailure is null ? Current : throw ReadFailure;

        public void Write(CoreAuthPersistedRefresh value)
        {
            if (WriteFailure is not null)
            {
                throw WriteFailure;
            }

            WriteCount++;
            Current = value;
        }

        public void Delete() => Current = null;
    }

    private sealed class FakeCoreAuthApi(MutableTimeProvider time) : ICoreAuthApi
    {
        private int _verifySequence;
        private int _refreshSequence;

        public List<string> VerifyInstallationIds { get; } = [];

        public List<string?> VerifyApiKeys { get; } = [];

        public List<string> RefreshTokens { get; } = [];

        public List<string> RevokedTokens { get; } = [];

        public int RefreshCount => RefreshTokens.Count;

        public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(60);

        public DateTimeOffset? ServerDate { get; set; }

        public Guid? IssuedCustomerId { get; set; }

        public (int Status, string? Code)? VerifyFailure { get; set; }

        public (int Status, string? Code)? RefreshFailure { get; set; }

        public Exception? RefreshException { get; set; }

        public Func<Task>? OnRefresh { get; set; }

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            string installationId,
            string? apiKey,
            CancellationToken cancellationToken)
        {
            VerifyInstallationIds.Add(installationId);
            VerifyApiKeys.Add(apiKey);
            if (VerifyFailure is { } failure)
            {
                return Task.FromResult(Failed<VerifyCustomerResponse>(failure));
            }

            _verifySequence++;
            return Task.FromResult(new ClinicHttpResult<VerifyCustomerResponse>(
                true,
                200,
                new VerifyCustomerResponse
                {
                    AccessToken = $"access-v{_verifySequence}",
                    RefreshToken = Opaque($"v{_verifySequence}"),
                    ExpiresAt = (ServerDate ?? time.UtcNowValue) + Lifetime,
                    CustomerId = (IssuedCustomerId ?? customerId).ToString("D"),
                    ProductId = productId,
                },
                null)
            {
                ServerDate = ServerDate,
            });
        }

        public async Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            RefreshTokens.Add(refreshToken);
            if (OnRefresh is not null)
            {
                await OnRefresh();
            }

            if (RefreshException is not null)
            {
                throw RefreshException;
            }

            if (RefreshFailure is { } failure)
            {
                return Failed<RefreshResponse>(failure);
            }

            _refreshSequence++;
            return new ClinicHttpResult<RefreshResponse>(
                true,
                200,
                new RefreshResponse
                {
                    AccessToken = $"access-r{_refreshSequence}",
                    RefreshToken = Opaque($"r{_refreshSequence}"),
                    ExpiresAt = (ServerDate ?? time.UtcNowValue) + Lifetime,
                },
                null)
            {
                ServerDate = ServerDate,
            };
        }

        public Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken)
        {
            RevokedTokens.Add(refreshToken);
            return Task.FromResult(true);
        }

        private static ClinicHttpResult<T> Failed<T>((int Status, string? Code) failure) =>
            new(false, failure.Status, default, "failed")
            {
                ErrorCodes = failure.Code is null ? [] : [failure.Code],
            };
    }
}
