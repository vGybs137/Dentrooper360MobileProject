using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class DevicePairingServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DeviceId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task PairAsync_RotatesDeviceApiKeyProvisionsRecoveryCredentialAndAuditsFirstClinic()
    {
        FakeDevicePairingRepository repository = new();
        RecordingAuthAuditService audit = new();
        StubCrm crm = new();
        FakeRecoveryService recovery = new();
        DevicePairingService service = CreateService(repository, audit, crm, recovery);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(1, crm.Calls);
        Assert.Equal(1, recovery.IssuedCount);
        Assert.Equal(PairKinds.First, response.Data!.PairKind);
        Assert.Equal("device-access", response.Data.AccessToken);
        Assert.Equal("device-opaque-refresh", response.Data.RefreshToken);
        Assert.True(Guid.TryParse(response.Data.DeviceApiKey, out Guid rotated));
        Assert.Equal(HashApiKey(rotated), repository.Items[0].ApiKeyHash);
        Assert.Null(repository.Items[0].RegistrationKeyHash);
        Assert.Equal(CustomerId, repository.Items[0].CustomerId);
        Assert.Contains(audit.Events, item =>
            item.EventType == AuthAuditEventType.PairFirstClinic && item.Succeeded);
    }

    [Fact]
    public async Task PairAsync_RegistersDeviceWithOneAttemptWhenCustomerIdIsNull()
    {
        FakeDevicePairingRepository repository = new();
        RecordingAuthAuditService audit = new();
        StubCrm crm = new();
        DevicePairingService service = CreateService(repository, audit, crm);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(customerId: null),
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(0, crm.Calls);
        Assert.Equal(401, response.StatusCode);
        Assert.Equal(AuthErrorCodes.PairingFailed, response.Errors![0].Code);
        Assert.Null(repository.Items[0].RegistrationKeyHash);
        Assert.Single(repository.Items);
        Assert.Null(repository.Items[0].CustomerId);
        Assert.Equal(1, repository.Items[0].FailedAttempts);
        Assert.Contains(audit.Events, item =>
            item.EventType == AuthAuditEventType.PairFailed && !item.Succeeded);
    }

    [Fact]
    public async Task PairAsync_LocksDeviceAfterMaxFailedAttempts()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingService service = CreateService(repository);
        PairRequest failedRequest = CreateRequest(customerId: null);

        ServiceResponse<PairResponse>? response = null;
        for (int i = 0; i < DevicePairingDefaults.MaxFailedAttempts; i++)
            response = await service.PairAsync(failedRequest, CancellationToken.None);

        Assert.Equal(AuthErrorCodes.DeviceLocked, response!.Errors![0].Code);
        Assert.True(repository.Items[0].IsLocked);
        Assert.Equal(DevicePairingDefaults.MaxFailedAttempts, repository.Items[0].FailedAttempts);
        Assert.Equal(3, DevicePairingDefaults.MaxFailedAttempts);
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
        DevicePairingService service = CreateService(repository);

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
        DevicePairingService service = CreateService(repository);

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
        DevicePairingService service = CreateService(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.Equal(409, response.StatusCode);
        Assert.Equal(AuthErrorCodes.MaxDevicesReached, response.Errors![0].Code);
        Assert.Equal(1, repository.Items.Single(item => item.DeviceId == DeviceId).FailedAttempts);
    }

    [Fact]
    public async Task PairAsync_AllowsSecondDistinctCustomerAsAdditionalClinic()
    {
        Guid otherCustomerId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(DeviceId, otherCustomerId));
        RecordingAuthAuditService audit = new();
        DevicePairingService service = CreateService(repository, audit);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(PairKinds.Additional, response.Data!.PairKind);
        Assert.Equal(2, repository.Items.Count(item => item.DeviceId == DeviceId && item.CustomerId is not null));
        Assert.Contains(audit.Events, item =>
            item.EventType == AuthAuditEventType.PairAdditionalClinic && item.Succeeded);
    }

    [Fact]
    public async Task PairAsync_RePairingSameCustomer_PreservesRegistrationIdAndRotatesDeviceApiKey()
    {
        FakeDevicePairingRepository repository = new();
        DevicePairingRecord existing = CreateStoredPairing(DeviceId, CustomerId);
        repository.Items.Add(existing);
        string previousHash = existing.ApiKeyHash;
        DevicePairingService service = CreateService(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(PairKinds.First, response.Data!.PairKind);
        Assert.Single(repository.Items, item => item.DeviceId == DeviceId);
        Assert.Equal(existing.Id, repository.Items[0].Id);
        Assert.NotEqual(previousHash, repository.Items[0].ApiKeyHash);
        Assert.Equal(HashApiKey(Guid.Parse(response.Data.DeviceApiKey)), repository.Items[0].ApiKeyHash);
    }

    [Fact]
    public async Task PairAsync_ReturnsMaxCustomersReachedWhenDeviceAlreadyHasTwoCustomers()
    {
        Guid customerA = Guid.Parse("44444444-4444-4444-4444-444444444444");
        Guid customerB = Guid.Parse("55555555-5555-5555-5555-555555555555");
        Guid customerC = Guid.Parse("66666666-6666-6666-6666-666666666666");
        FakeDevicePairingRepository repository = new();
        repository.Items.Add(CreateStoredPairing(DeviceId, customerA));
        repository.Items.Add(CreateStoredPairing(DeviceId, customerB));
        DevicePairingService service = CreateService(repository);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(customerC.ToString()),
            CancellationToken.None);

        Assert.Equal(409, response.StatusCode);
        Assert.Equal(AuthErrorCodes.MaxCustomersReached, response.Errors![0].Code);
        Assert.Equal(2, repository.Items.Count(item => item.DeviceId == DeviceId && item.CustomerId is not null));
    }

    [Fact]
    public async Task PairAsync_ReturnsCustomerInvalidAndDoesNotPairWhenCrmRejectsCustomer()
    {
        FakeDevicePairingRepository repository = new();
        StubCrm crm = new(isValid: false);
        DevicePairingService service = CreateService(repository, crm: crm);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.Equal(403, response.StatusCode);
        Assert.Equal(AuthErrorCodes.CustomerInvalid, response.Errors![0].Code);
        Assert.Equal(1, crm.Calls);
        Assert.Null(repository.Items[0].CustomerId);
        Assert.Null(repository.Items[0].PairedAt);
        Assert.Equal(1, repository.Items[0].FailedAttempts);
        Assert.Null(repository.Items[0].RegistrationKeyHash);
    }

    [Fact]
    public async Task PairAsync_ReturnsRetryableErrorWithoutCountingFailureWhenCrmIsUnavailable()
    {
        FakeDevicePairingRepository repository = new();
        RecordingAuthAuditService audit = new();
        StubCrm crm = new(unavailable: true);
        DevicePairingService service = CreateService(repository, audit, crm);

        ServiceResponse<PairResponse> response = await service.PairAsync(
            CreateRequest(CustomerId.ToString()),
            CancellationToken.None);

        Assert.Equal(503, response.StatusCode);
        Assert.Equal(AuthErrorCodes.CustomerValidationUnavailable, response.Errors![0].Code);
        Assert.Empty(repository.Items);
        Assert.Contains(audit.Events, item =>
            item.EventType == AuthAuditEventType.PairFailed
            && item.FailureReason == AuthErrorCodes.CustomerValidationUnavailable);
    }

    private static DevicePairingService CreateService(
        FakeDevicePairingRepository repository,
        IAuthAuditService? audit = null,
        StubCrm? crm = null,
        FakeRecoveryService? recovery = null) =>
        new(
            repository,
            crm ?? new StubCrm(),
            new StubSessionRefreshService(),
            recovery ?? new FakeRecoveryService(),
            audit ?? new RecordingAuthAuditService(),
            TimeProvider.System);

    private static PairRequest CreateRequest(string? customerId) =>
        new()
        {
            CustomerId = customerId,
            ProductId = "dentrooper360",
            DeviceId = DeviceId.ToString(),
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0"
        };

    private static DevicePairingRecord CreateStoredPairing(
        Guid? deviceId = null,
        Guid? customerId = null,
        Guid? apiKey = null,
        int failedAttempts = 0,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null)
    {
        string registrationHash = HashApiKey(apiKey ?? Guid.NewGuid());
        return new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            ProductId = "dentrooper360",
            DeviceId = deviceId ?? Guid.NewGuid(),
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0",
            ApiKeyHash = HashApiKey(Guid.NewGuid()),
            RegistrationKeyHash = registrationHash,
            FailedAttempts = failedAttempts,
            IsLocked = isLocked,
            LockedUntil = lockedUntil,
            UpdatedAt = DateTimeOffset.UtcNow,
            PairedAt = customerId is null ? null : DateTimeOffset.UtcNow
        };
    }

    private static string HashApiKey(Guid apiKey) =>
        RefreshTokenGenerator.HashToken(apiKey.ToString("D").ToLowerInvariant());

    private sealed class StubCrm(bool isValid = true, bool unavailable = false) : ICrmCustomerValidationClient
    {
        public int Calls { get; private set; }

        public Task<CrmCustomerValidationResult> ValidateAsync(
            string customerId,
            string productId,
            CancellationToken cancellationToken)
        {
            Calls++;
            if (unavailable)
                return Task.FromResult(CrmCustomerValidationResult.Unavailable());

            return Task.FromResult(isValid
                ? CrmCustomerValidationResult.Valid(customerId, productId)
                : CrmCustomerValidationResult.Invalid());
        }
    }

    private sealed class StubSessionRefreshService : ISessionRefreshTokenService
    {
        public Task<CoreSessionTokens> IssueCoreSessionAsync(
            Guid customerId,
            string productId,
            string? installationId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<DeviceSessionTokens> IssueDeviceSessionAsync(
            Guid registrationId,
            Guid customerId,
            string productId,
            Guid deviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new DeviceSessionTokens
            {
                AccessToken = "device-access",
                RefreshToken = "device-opaque-refresh",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10),
                RefreshExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CustomerId = customerId.ToString("D"),
                ProductId = productId,
                DeviceId = deviceId.ToString("D"),
                SessionId = Guid.NewGuid(),
                RegistrationId = registrationId
            });

        public Task<SessionRefreshInspection> RotateAsync(
            string rawRefreshToken,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<SessionRefreshIdentity?> RevokeByRefreshTokenAsync(
            string rawRefreshToken,
            string reason,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RevokeSessionFamilyAsync(
            Guid sessionId,
            string reason,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeRecoveryService : IRegistrationRecoveryCredentialService
    {
        public int IssuedCount { get; private set; }

        public Task<IssuedRegistrationRecoveryCredential> IssueForRegistrationAsync(
            Guid devicePairingId,
            Guid customerId,
            string productId,
            Guid deviceId,
            CancellationToken cancellationToken)
        {
            IssuedCount++;
            return Task.FromResult(new IssuedRegistrationRecoveryCredential
            {
                CredentialId = Guid.NewGuid(),
                FamilyId = Guid.NewGuid(),
                RawToken = RefreshTokenGenerator.GenerateOpaqueToken(),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(365)
            });
        }

        public Task<RegistrationRecoveryRotationResult> RotateAsync(
            string rawCredential,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> RevokeByRegistrationAsync(
            Guid devicePairingId,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(0);
    }

    private sealed class RecordingAuthAuditService : IAuthAuditService
    {
        public List<AuthAuditEvent> Events { get; } = [];

        public Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken)
        {
            Events.Add(auditEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDevicePairingRepository : IDevicePairingRepository
    {
        public List<DevicePairingRecord> Items { get; } = [];

        public Task<DevicePairingRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(item => item.Id == id));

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

        public Task<DevicePairingRecord?> GetByRegistrationKeyHashAsync(
            string registrationKeyHash,
            CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(item =>
                item.RegistrationKeyHash == registrationKeyHash));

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
                RegistrationKeyHash = pairing.RegistrationKeyHash,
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
                Id = existing?.Id ?? pairing.Id,
                CustomerId = pairing.CustomerId,
                ProductId = pairing.ProductId,
                DeviceId = pairing.DeviceId,
                DeviceName = pairing.DeviceName,
                Platform = pairing.Platform,
                Version = pairing.Version,
                ApiKeyHash = pairing.ApiKeyHash,
                RegistrationKeyHash = pairing.RegistrationKeyHash,
                PairedAt = existing?.PairedAt ?? succeededAt,
                UpdatedAt = succeededAt,
                FailedAttempts = 0,
                IsLocked = false,
                LockedUntil = null
            };

            Replace(existing, updated);
            return Task.FromResult(updated);
        }

        public Task<bool> RemoveByDeviceAndCustomerAsync(
            Guid deviceId,
            Guid customerId,
            CancellationToken cancellationToken)
        {
            DevicePairingRecord? existing = Items.FirstOrDefault(item =>
                item.DeviceId == deviceId && item.CustomerId == customerId);
            if (existing is null)
                return Task.FromResult(false);

            Items.Remove(existing);
            return Task.FromResult(true);
        }

        private void Replace(DevicePairingRecord? existing, DevicePairingRecord updated)
        {
            if (existing is not null)
                Items.Remove(existing);

            Items.Add(updated);
        }
    }
}
