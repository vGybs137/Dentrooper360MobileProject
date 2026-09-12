using Clinic.Application.Auth;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Security;
using Clinic.Application.Auth.Services;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class DevicePairingServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DeviceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ApiKey = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task PairAsync_SavesCustomerIdWhenVerificationSucceeds()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(DeviceId.ToString(), response.Data!.DeviceId);
        Assert.Equal(CustomerId.ToString(), response.Data.CustomerId);
        Assert.Equal(CustomerId, repository.Items[0].CustomerId);
        Assert.Equal(0, repository.Items[0].FailedAttempts);
        Assert.Equal(HashApiKey(ApiKey), repository.Items[0].ApiKeyHash);
    }

    [Fact]
    public async Task PairAsync_RegistersDeviceWithOneAttemptWhenCustomerIdIsNull()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(customerId: null),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.PairingFailed, response.Errors![0].Code);
        Assert.Single(repository.Items);
        Assert.Null(repository.Items[0].CustomerId);
        Assert.Equal(1, repository.Items[0].FailedAttempts);
    }

    [Fact]
    public async Task PairAsync_IncrementsFailedAttemptsOnLaterNullCustomerId()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingService service = new(repository);
        PairRequest failedRequest = CreateRequest(customerId: null);

        await service.PairAsync(failedRequest, CancellationToken.None);
        ServiceResponse<PairResponse> response = await service.PairAsync(
            failedRequest,
            CancellationToken.None);

        Assert.Equal(AuthErrorCodes.PairingFailed, response.Errors![0].Code);
        Assert.Equal(2, repository.Items[0].FailedAttempts);
        Assert.Null(repository.Items[0].CustomerId);
    }

    [Fact]
    public async Task PairAsync_LocksDeviceAfterFiveFailedAttempts()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingService service = new(repository);
        PairRequest failedRequest = CreateRequest(customerId: null);

        ServiceResponse<PairResponse>? response = null;
        for (int i = 0; i < DevicePairingDefaults.MaxFailedAttempts; i++)
            response = await service.PairAsync(failedRequest, CancellationToken.None);

        Assert.Equal(AuthErrorCodes.DeviceLocked, response!.Errors![0].Code);
        Assert.True(repository.Items[0].IsLocked);
        Assert.Equal(DevicePairingDefaults.MaxFailedAttempts, repository.Items[0].FailedAttempts);
    }

    [Fact]
    public async Task PairAsync_DoesNotIncrementWhenDeviceIsLocked()
    {
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(
            DeviceId,
            customerId: null,
            failedAttempts: DevicePairingDefaults.MaxFailedAttempts,
            isLocked: true,
            lockedUntil: DateTimeOffset.UtcNow.AddMinutes(10)));
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.Equal(AuthErrorCodes.DeviceLocked, response.Errors![0].Code);
        Assert.Equal(DevicePairingDefaults.MaxFailedAttempts, repository.Items[0].FailedAttempts);
        Assert.Null(repository.Items[0].CustomerId);
    }

    [Fact]
    public async Task PairAsync_CompletesPairingAfterFailedAttemptsWhenCustomerIdIsPresent()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingService service = new(repository);

        await service.PairAsync(CreateRequest(customerId: null), CancellationToken.None);
        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(CustomerId, repository.Items[0].CustomerId);
        Assert.Equal(0, repository.Items[0].FailedAttempts);
        Assert.False(repository.Items[0].IsLocked);
    }

    [Fact]
    public async Task PairAsync_ReturnsMaxDevicesReachedWhenCustomerAlreadyHasThreeDevices()
    {
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(Guid.NewGuid(), CustomerId));
        repository.Items.Add(CreateStoredPairing(Guid.NewGuid(), CustomerId));
        repository.Items.Add(CreateStoredPairing(Guid.NewGuid(), CustomerId));
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.Equal(409, response.StatusCode);
        Assert.Equal(AuthErrorCodes.MaxDevicesReached, response.Errors![0].Code);
        Assert.Equal(1, repository.Items.Single(item => item.DeviceId == DeviceId).FailedAttempts);
    }

    [Fact]
    public async Task PairAsync_AllowsSecondDistinctCustomerOnSameDevice()
    {
        Guid otherCustomerId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(DeviceId, otherCustomerId, ApiKey));
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(2, repository.Items.Count(item => item.DeviceId == DeviceId && item.CustomerId is not null));
        Assert.Contains(repository.Items, item => item.CustomerId == CustomerId);
        Assert.Contains(repository.Items, item => item.CustomerId == otherCustomerId);
    }

    [Fact]
    public async Task PairAsync_RePairingSameCustomer_IsIdempotent()
    {
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(DeviceId, CustomerId, ApiKey));
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Single(repository.Items.Where(item => item.DeviceId == DeviceId));
        Assert.Equal(CustomerId, repository.Items[0].CustomerId);
    }

    [Fact]
    public async Task PairAsync_ReturnsMaxCustomersReachedWhenDeviceAlreadyHasTwoCustomers()
    {
        Guid customerA = Guid.Parse("44444444-4444-4444-4444-444444444444");
        Guid customerB = Guid.Parse("55555555-5555-5555-5555-555555555555");
        Guid customerC = Guid.Parse("66666666-6666-6666-6666-666666666666");
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(DeviceId, customerA, ApiKey));
        repository.Items.Add(CreateStoredPairing(DeviceId, customerB, ApiKey));
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(customerC.ToString()),
            CancellationToken.None);

        Assert.Equal(409, response.StatusCode);
        Assert.Equal(AuthErrorCodes.MaxCustomersReached, response.Errors![0].Code);
        Assert.Equal(2, repository.Items.Count(item => item.DeviceId == DeviceId && item.CustomerId is not null));
    }

    [Fact]
    public async Task PairAsync_ReturnsApiKeyAlreadyInUseWhenKeyBelongsToAnotherDevice()
    {
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(Guid.NewGuid(), CustomerId, ApiKey));
        DevicePairingService service = new(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.Equal(409, response.StatusCode);
        Assert.Equal(AuthErrorCodes.ApiKeyAlreadyInUse, response.Errors![0].Code);
    }

    private static PairRequest CreateRequest(string? customerId) =>
        new()
        {
            CustomerId = customerId,
            ProductId = "dentrooper360",
            DeviceId = DeviceId.ToString(),
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0",
            XApiKey = ApiKey.ToString()
        };

    private static DevicePairingRecord CreateStoredPairing(
        Guid? deviceId = null,
        Guid? customerId = null,
        Guid? apiKey = null,
        int failedAttempts = 0,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            ProductId = "dentrooper360",
            DeviceId = deviceId ?? Guid.NewGuid(),
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0",
            ApiKeyHash = HashApiKey(apiKey ?? Guid.NewGuid()),
            FailedAttempts = failedAttempts,
            IsLocked = isLocked,
            LockedUntil = lockedUntil,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    private static string HashApiKey(Guid apiKey) =>
        RefreshTokenGenerator.HashToken(apiKey.ToString("D").ToLowerInvariant());

    private sealed class FakeDevicePairingRepository : IDevicePairingRepository
    {
        public List<DevicePairingRecord> Items { get; } = [];

        public Task<IReadOnlyList<DevicePairingRecord>> ListByDeviceIdAsync(
            Guid deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DevicePairingRecord>>(
                Items.Where(item => item.DeviceId == deviceId).ToList());

        public Task<DevicePairingRecord?> GetByDeviceAndCustomerAsync(
            Guid deviceId,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(item =>
                item.DeviceId == deviceId && item.CustomerId == customerId));

        public Task<DevicePairingRecord?> GetByApiKeyHashAsync(
            string apiKeyHash,
            CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(item => item.ApiKeyHash == apiKeyHash));

        public Task<DevicePairingRecord?> GetByApiKeyHashAndCustomerAsync(
            string apiKeyHash,
            Guid customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(item =>
                item.ApiKeyHash == apiKeyHash && item.CustomerId == customerId));

        public Task<int> CountSuccessfulByCustomerAsync(
            Guid customerId,
            Guid? excludeDeviceId,
            CancellationToken cancellationToken)
        {
            int count = Items.Count(item =>
                item.CustomerId == customerId &&
                (excludeDeviceId is null || item.DeviceId != excludeDeviceId));

            return Task.FromResult(count);
        }

        public Task<int> CountSuccessfulCustomersByDeviceAsync(
            Guid deviceId,
            CancellationToken cancellationToken)
        {
            int count = Items
                .Where(item => item.DeviceId == deviceId && item.CustomerId is not null)
                .Select(item => item.CustomerId!.Value)
                .Distinct()
                .Count();

            return Task.FromResult(count);
        }

        public Task<DevicePairingRecord> RecordFailureAsync(
            DevicePairingRecord pairing,
            DateTimeOffset failedAt,
            CancellationToken cancellationToken)
        {
            DevicePairingRecord? existing = Items.FirstOrDefault(item =>
                item.DeviceId == pairing.DeviceId && item.CustomerId is null)
                ?? Items.FirstOrDefault(item => item.DeviceId == pairing.DeviceId);

            int attempts = existing?.FailedAttempts ?? 0;
            bool isLocked = existing?.IsLocked ?? false;
            DateTimeOffset? lockedUntil = existing?.LockedUntil;

            if (isLocked && lockedUntil is { } until && until <= failedAt)
            {
                isLocked = false;
                lockedUntil = null;
                attempts = 0;
            }

            attempts++;
            if (attempts >= DevicePairingDefaults.MaxFailedAttempts)
            {
                isLocked = true;
                lockedUntil = failedAt.Add(DevicePairingDefaults.LockoutDuration);
            }

            DevicePairingRecord updated = new()
            {
                Id = existing?.Id ?? Guid.NewGuid(),
                CustomerId = existing?.CustomerId,
                ProductId = pairing.ProductId,
                DeviceId = pairing.DeviceId,
                DeviceName = pairing.DeviceName,
                Platform = pairing.Platform,
                Version = pairing.Version,
                ApiKeyHash = pairing.ApiKeyHash,
                PairedAt = existing?.PairedAt,
                UpdatedAt = failedAt,
                FailedAttempts = attempts,
                IsLocked = isLocked,
                LockedUntil = lockedUntil
            };

            Replace(existing, updated);
            return Task.FromResult(updated);
        }

        public Task<DevicePairingRecord> UpsertSuccessAsync(
            DevicePairingRecord pairing,
            DateTimeOffset succeededAt,
            CancellationToken cancellationToken)
        {
            DevicePairingRecord? existing = null;
            if (pairing.CustomerId is { } customerId)
            {
                existing = Items.FirstOrDefault(item =>
                    item.DeviceId == pairing.DeviceId && item.CustomerId == customerId)
                    ?? Items.FirstOrDefault(item =>
                        item.DeviceId == pairing.DeviceId && item.CustomerId is null);
            }

            DevicePairingRecord updated = new()
            {
                Id = existing?.Id ?? Guid.NewGuid(),
                CustomerId = pairing.CustomerId,
                ProductId = pairing.ProductId,
                DeviceId = pairing.DeviceId,
                DeviceName = pairing.DeviceName,
                Platform = pairing.Platform,
                Version = pairing.Version,
                ApiKeyHash = pairing.ApiKeyHash,
                PairedAt = existing?.PairedAt ?? succeededAt,
                UpdatedAt = succeededAt,
                FailedAttempts = 0,
                IsLocked = false,
                LockedUntil = null
            };

            Replace(existing, updated);
            return Task.FromResult(updated);
        }

        private void Replace(DevicePairingRecord? existing, DevicePairingRecord updated)
        {
            if (existing is not null)
                Items.Remove(existing);

            Items.Add(updated);
        }
    }
}
