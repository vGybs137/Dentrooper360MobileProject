using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CoreAuthCredentialStorageTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private const string ProductId = "dentrooper360";
    private static readonly string RefreshToken = "rt_storage_".PadRight(48, 'A');

    [Fact]
    public void Dpapi_store_round_trips_active_and_blocked_records()
    {
        using var directory = new TempConfigDirectory();
        var store = new DpapiCoreAuthRefreshTokenStore(directory.Path);

        store.Write(new CoreAuthPersistedRefresh
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            RefreshToken = RefreshToken,
            CustomerId = CustomerId,
            ProductId = ProductId,
            InstallationId = "installation-1",
            State = CoreAuthPersistedRefresh.ActiveState,
        });

        var active = store.Read()!;
        Assert.False(active.IsLegacy);
        Assert.False(active.IsBlocked);
        Assert.Equal(RefreshToken, active.RefreshToken);
        Assert.Equal("installation-1", active.InstallationId);

        store.Write(new CoreAuthPersistedRefresh
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            CustomerId = CustomerId,
            ProductId = ProductId,
            State = CoreAuthPersistedRefresh.BlockedState,
            BlockedReason = CoreAuthErrorCodes.RefreshTokenReuseDetected,
        });

        var blocked = new DpapiCoreAuthRefreshTokenStore(directory.Path).Read()!;
        Assert.True(blocked.IsBlocked);
        Assert.Null(blocked.RefreshToken);
        Assert.Equal(CoreAuthErrorCodes.RefreshTokenReuseDetected, blocked.BlockedReason);
    }

    [Fact]
    public void Dpapi_store_protects_the_file_and_leaves_no_temporary_files()
    {
        using var directory = new TempConfigDirectory();
        var store = new DpapiCoreAuthRefreshTokenStore(directory.Path);

        for (var index = 0; index < 3; index++)
        {
            store.Write(ActiveRecord(RefreshToken + index));
        }

        var path = Path.Combine(directory.Path, DpapiCoreAuthRefreshTokenStore.FileName);
        var bytes = File.ReadAllBytes(path);
        Assert.DoesNotContain(RefreshToken, Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
        Assert.Equal(RefreshToken + 2, store.Read()!.RefreshToken);
        Assert.Equal(
            [DpapiCoreAuthRefreshTokenStore.FileName],
            Directory.GetFiles(directory.Path).Select(Path.GetFileName).Where(name => name != "service-config.json"));
    }

    [Fact]
    public void Dpapi_store_reads_a_legacy_record_as_legacy()
    {
        using var directory = new TempConfigDirectory();
        var json = JsonSerializer.Serialize(new
        {
            refresh_token = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJsZWdhY3kifQ.c2ln",
            customer_id = CustomerId,
            product_id = ProductId,
        });
        File.WriteAllBytes(
            Path.Combine(directory.Path, DpapiCoreAuthRefreshTokenStore.FileName),
            ProtectedData.Protect(Encoding.UTF8.GetBytes(json), null, DataProtectionScope.LocalMachine));

        var record = new DpapiCoreAuthRefreshTokenStore(directory.Path).Read()!;

        Assert.True(record.IsLegacy);
        Assert.False(record.IsBlocked);
        Assert.Equal(CustomerId, record.CustomerId);
    }

    [Fact]
    public void Dpapi_store_rejects_an_unreadable_file()
    {
        using var directory = new TempConfigDirectory();
        File.WriteAllBytes(Path.Combine(directory.Path, DpapiCoreAuthRefreshTokenStore.FileName), [1, 2, 3, 4]);

        Assert.Throws<InvalidOperationException>(() => new DpapiCoreAuthRefreshTokenStore(directory.Path).Read());
    }

    [Fact]
    public void Dpapi_store_requires_a_refresh_token_for_active_records()
    {
        using var directory = new TempConfigDirectory();
        var store = new DpapiCoreAuthRefreshTokenStore(directory.Path);

        Assert.ThrowsAny<ArgumentException>(() => store.Write(new CoreAuthPersistedRefresh
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            CustomerId = CustomerId,
            ProductId = ProductId,
            State = CoreAuthPersistedRefresh.ActiveState,
        }));
    }

    [Fact]
    public async Task Session_survives_restart_through_the_dpapi_store()
    {
        using var directory = new TempConfigDirectory();
        var api = new SequencedAuthApi();

        var first = CreateSession(directory.Path, api);
        Assert.True((await first.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        var restarted = CreateSession(directory.Path, api);
        Assert.True((await restarted.EstablishAsync(CustomerId, ProductId, CancellationToken.None)).Succeeded);

        Assert.Equal(1, api.VerifyCount);
        Assert.Equal(["rt_verify_".PadRight(48, 'A')], api.RefreshTokens);
        Assert.Equal(api.InstallationIds[0], new FileCoreInstallationIdStore(directory.Path).GetOrCreate());
    }

    [Fact]
    public void Installation_id_is_stable_and_distinct_per_directory()
    {
        using var directoryA = new TempConfigDirectory();
        using var directoryB = new TempConfigDirectory();

        var first = new FileCoreInstallationIdStore(directoryA.Path).GetOrCreate();
        var second = new FileCoreInstallationIdStore(directoryA.Path).GetOrCreate();
        var other = new FileCoreInstallationIdStore(directoryB.Path).GetOrCreate();

        Assert.True(Guid.TryParse(first, out _));
        Assert.Equal(first, second);
        Assert.NotEqual(first, other);

        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directoryA.Path, FileCoreInstallationIdStore.FileName)));
        Assert.Equal(first, document.RootElement.GetProperty("installation_id").GetString());
    }

    [Fact]
    public void Installation_id_is_created_once_under_concurrency()
    {
        using var directory = new TempConfigDirectory();

        var ids = Enumerable.Range(0, 16)
            .AsParallel()
            .Select(_ => new FileCoreInstallationIdStore(directory.Path).GetOrCreate())
            .ToArray();

        Assert.Single(ids.Distinct());
    }

    [Fact]
    public void Corrupt_installation_id_file_is_not_regenerated()
    {
        using var directory = new TempConfigDirectory();
        var path = Path.Combine(directory.Path, FileCoreInstallationIdStore.FileName);
        File.WriteAllText(path, """{"installation_id":"not-a-guid"}""");

        Assert.Throws<InvalidOperationException>(() => new FileCoreInstallationIdStore(directory.Path).GetOrCreate());
        Assert.Equal("""{"installation_id":"not-a-guid"}""", File.ReadAllText(path));
    }

    [Theory]
    [InlineData(401, CoreAuthErrorCodes.SessionRevoked, CoreAuthFailureKind.Terminal)]
    [InlineData(401, CoreAuthErrorCodes.RefreshTokenReuseDetected, CoreAuthFailureKind.Terminal)]
    [InlineData(401, CoreAuthErrorCodes.InvalidRefreshToken, CoreAuthFailureKind.Terminal)]
    [InlineData(403, CoreAuthErrorCodes.CustomerInvalid, CoreAuthFailureKind.Terminal)]
    [InlineData(401, CoreAuthErrorCodes.InvalidApiKey, CoreAuthFailureKind.Terminal)]
    [InlineData(401, CoreAuthErrorCodes.RefreshTokenExpired, CoreAuthFailureKind.Expired)]
    [InlineData(401, CoreAuthErrorCodes.SessionExpired, CoreAuthFailureKind.Expired)]
    [InlineData(401, CoreAuthErrorCodes.AccessTokenExpired, CoreAuthFailureKind.AccessTokenRejected)]
    [InlineData(401, CoreAuthErrorCodes.InvalidAccessToken, CoreAuthFailureKind.AccessTokenRejected)]
    [InlineData(503, CoreAuthErrorCodes.CustomerValidationUnavailable, CoreAuthFailureKind.Transient)]
    [InlineData(0, null, CoreAuthFailureKind.Transient)]
    [InlineData(408, null, CoreAuthFailureKind.Transient)]
    [InlineData(429, null, CoreAuthFailureKind.Transient)]
    [InlineData(500, null, CoreAuthFailureKind.Transient)]
    [InlineData(401, null, CoreAuthFailureKind.Rejected)]
    [InlineData(400, "VALIDATION_FAILED", CoreAuthFailureKind.Rejected)]
    public void Failures_are_classified_by_backend_error_code(int status, string? code, CoreAuthFailureKind expected) =>
        Assert.Equal(expected, CoreAuthFailureClassifier.Classify(status, code is null ? [] : [code]));

    private static CoreAuthSessionService CreateSession(string directory, ICoreAuthApi api) =>
        new(
            api,
            new DpapiCoreAuthRefreshTokenStore(directory),
            new FileCoreInstallationIdStore(directory),
            NullLogger<CoreAuthSessionService>.Instance,
            TimeProvider.System,
            "tenant-key");

    private static CoreAuthPersistedRefresh ActiveRecord(string refreshToken) =>
        new()
        {
            FormatVersion = CoreAuthPersistedRefresh.CurrentFormatVersion,
            RefreshToken = refreshToken,
            CustomerId = CustomerId,
            ProductId = ProductId,
            State = CoreAuthPersistedRefresh.ActiveState,
        };

    private sealed class SequencedAuthApi : ICoreAuthApi
    {
        private int _refreshSequence;

        public int VerifyCount { get; private set; }

        public List<string> InstallationIds { get; } = [];

        public List<string> RefreshTokens { get; } = [];

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            string installationId,
            string? apiKey,
            CancellationToken cancellationToken)
        {
            VerifyCount++;
            InstallationIds.Add(installationId);
            return Task.FromResult(new ClinicHttpResult<VerifyCustomerResponse>(
                true,
                200,
                new VerifyCustomerResponse
                {
                    AccessToken = "access-verify",
                    RefreshToken = "rt_verify_".PadRight(48, 'A'),
                    ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                    CustomerId = customerId.ToString("D"),
                    ProductId = productId,
                },
                null));
        }

        public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            RefreshTokens.Add(refreshToken);
            _refreshSequence++;
            return Task.FromResult(new ClinicHttpResult<RefreshResponse>(
                true,
                200,
                new RefreshResponse
                {
                    AccessToken = $"access-refresh-{_refreshSequence}",
                    RefreshToken = $"rt_refresh_{_refreshSequence}_".PadRight(48, 'A'),
                    ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                },
                null));
        }

        public Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken) => Task.FromResult(true);
    }
}
