using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CoreAuthSessionServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private const string ProductId = "dentrooper360";

    [Fact]
    public async Task Establish_calls_verify_customer_and_persists_refresh()
    {
        var api = new FakeAuthClinicApi();
        var store = new InMemoryRefreshTokenStore();
        var service = CreateService(api, store);

        var result = await service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(service.HasSession);
        Assert.Equal(1, api.VerifyCount);
        Assert.Equal(0, api.RefreshCount);
        Assert.Equal("refresh-1", store.Current!.RefreshToken);
        Assert.Equal(CustomerId, store.Current.CustomerId);
        Assert.Equal(ProductId, store.Current.ProductId);

        var token = await service.GetAccessTokenAsync(CancellationToken.None);
        Assert.True(token.Succeeded);
        Assert.Equal("access-1", token.AccessToken);
    }

    [Fact]
    public async Task Establish_uses_persisted_refresh_before_verify()
    {
        var api = new FakeAuthClinicApi();
        var store = new InMemoryRefreshTokenStore
        {
            Current = new CoreAuthPersistedRefresh
            {
                RefreshToken = "refresh-persisted",
                CustomerId = CustomerId,
                ProductId = ProductId,
            },
        };
        var service = CreateService(api, store);

        var result = await service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(0, api.VerifyCount);
        Assert.Equal(1, api.RefreshCount);
        Assert.Equal(["refresh-persisted"], api.RefreshTokens);
        Assert.Equal("refresh-2", store.Current!.RefreshToken);

        var token = await service.GetAccessTokenAsync(CancellationToken.None);
        Assert.Equal("access-2", token.AccessToken);
    }

    [Fact]
    public async Task Establish_falls_back_to_verify_when_persisted_refresh_fails()
    {
        var api = new FakeAuthClinicApi
        {
            RefreshResult = new ClinicHttpResult<RefreshResponse>(false, 401, null, "INVALID_REFRESH_TOKEN"),
        };
        var store = new InMemoryRefreshTokenStore
        {
            Current = new CoreAuthPersistedRefresh
            {
                RefreshToken = "stale-refresh",
                CustomerId = CustomerId,
                ProductId = ProductId,
            },
        };
        var service = CreateService(api, store);

        var result = await service.EstablishAsync(CustomerId, ProductId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(1, api.RefreshCount);
        Assert.Equal(1, api.VerifyCount);
        Assert.Equal("refresh-1", store.Current!.RefreshToken);
    }

    [Fact]
    public async Task GetAccessToken_single_flights_parallel_refresh_after_expiry()
    {
        var refreshStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRefresh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var time = new MutableTimeProvider(DateTimeOffset.Parse("2026-11-03T12:00:00Z"));
        var api = new FakeAuthClinicApi
        {
            OnRefresh = async _ =>
            {
                refreshStarted.TrySetResult();
                await releaseRefresh.Task;
            },
        };
        var store = new InMemoryRefreshTokenStore();
        var service = CreateService(api, store, time);

        Assert.True((await service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.Equal(1, api.VerifyCount);

        time.UtcNowValue = DateTimeOffset.Parse("2026-11-03T18:10:00Z");

        var first = service.GetAccessTokenAsync(CancellationToken.None);
        await refreshStarted.Task;

        var second = service.GetAccessTokenAsync(CancellationToken.None);
        releaseRefresh.TrySetResult();

        var results = await Task.WhenAll(first, second);

        Assert.All(results, result => Assert.True(result.Succeeded));
        Assert.Equal(1, api.RefreshCount);
        Assert.Equal("access-2", results[0].AccessToken);
        Assert.Equal("access-2", results[1].AccessToken);
    }

    [Fact]
    public async Task ForceReauthenticate_refreshes_then_falls_back_to_verify()
    {
        var api = new FakeAuthClinicApi();
        var store = new InMemoryRefreshTokenStore();
        var service = CreateService(api, store);

        Assert.True((await service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        api.RefreshResult = new ClinicHttpResult<RefreshResponse>(false, 401, null, "INVALID_REFRESH_TOKEN");

        var result = await service.ForceReauthenticateAsync(CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(1, api.RefreshCount);
        Assert.Equal(2, api.VerifyCount);

        var token = await service.GetAccessTokenAsync(CancellationToken.None);
        Assert.Equal("access-1", token.AccessToken);
    }

    [Fact]
    public async Task Invalidate_clears_memory_and_persisted_refresh()
    {
        var api = new FakeAuthClinicApi();
        var store = new InMemoryRefreshTokenStore();
        var service = CreateService(api, store);

        Assert.True((await service.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);
        Assert.NotNull(store.Current);

        service.Invalidate();

        Assert.False(service.HasSession);
        Assert.Null(store.Current);

        var token = await service.GetAccessTokenAsync(CancellationToken.None);
        Assert.False(token.Succeeded);
    }

    private static CoreAuthSessionService CreateService(
        FakeAuthClinicApi api,
        ICoreAuthRefreshTokenStore store,
        TimeProvider? timeProvider = null) =>
        new(api, store, NullLogger<CoreAuthSessionService>.Instance, timeProvider ?? TimeProvider.System);

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNowValue { get; set; } = utcNow;

        public override DateTimeOffset GetUtcNow() => UtcNowValue;
    }

    private sealed class InMemoryRefreshTokenStore : ICoreAuthRefreshTokenStore
    {
        public CoreAuthPersistedRefresh? Current { get; set; }

        public CoreAuthPersistedRefresh? Read() => Current;

        public void Write(CoreAuthPersistedRefresh value) => Current = value;

        public void Delete() => Current = null;
    }

    private sealed class FakeAuthClinicApi : IClinicApiClient
    {
        private int _refreshSequence;

        public int VerifyCount { get; private set; }

        public int RefreshCount { get; private set; }

        public List<string> RefreshTokens { get; } = [];

        public ClinicHttpResult<RefreshResponse>? RefreshResult { get; set; }

        public Func<string, Task>? OnRefresh { get; set; }

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
            CoreFirstSyncRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public string? LastVerifyApiKey { get; private set; }

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken,
            string? apiKey = null)
        {
            VerifyCount++;
            LastVerifyApiKey = apiKey;
            return Task.FromResult(new ClinicHttpResult<VerifyCustomerResponse>(
                true,
                200,
                new VerifyCustomerResponse
                {
                    AccessToken = "access-1",
                    RefreshToken = "refresh-1",
                    ExpiresAt = DateTimeOffset.Parse("2099-01-01T00:00:00Z"),
                    CustomerId = customerId.ToString(),
                    ProductId = productId,
                },
                null));
        }

        public async Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken)
        {
            RefreshCount++;
            RefreshTokens.Add(refreshToken);

            if (OnRefresh is not null)
            {
                await OnRefresh(refreshToken);
            }

            if (RefreshResult is not null)
            {
                return RefreshResult;
            }

            _refreshSequence++;
            return new ClinicHttpResult<RefreshResponse>(
                true,
                200,
                new RefreshResponse
                {
                    AccessToken = $"access-{_refreshSequence + 1}",
                    RefreshToken = $"refresh-{_refreshSequence + 1}",
                    ExpiresAt = DateTimeOffset.Parse("2099-01-01T00:00:00Z"),
                },
                null);
        }
    }
}
