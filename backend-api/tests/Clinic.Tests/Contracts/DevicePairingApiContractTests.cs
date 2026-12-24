using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using Clinic.Application.Security;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class DevicePairingApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public DevicePairingApiContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pair_WithCustomerId_Returns200AndStoresHashedKey()
    {
        Guid customerId = Guid.NewGuid();
        Guid deviceId = Guid.NewGuid();

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal(deviceId, data.GetProperty("device_id").GetGuid());
        Assert.Equal(customerId, data.GetProperty("customer_id").GetGuid());
        Assert.Equal(PairKinds.First, data.GetProperty("pair_kind").GetString());
        Assert.True(data.GetProperty("paired_at").GetDateTimeOffset() <= DateTimeOffset.UtcNow);

        Guid deviceApiKey = data.GetProperty("device_api_key").GetGuid();
        AssertDeviceSession(data, customerId, deviceId);

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Equal(customerId, pairing.CustomerId);
        Assert.Equal(ApiKeyHasher.Hash(deviceApiKey.ToString()), pairing.ApiKeyHash);
        Assert.Null(pairing.RegistrationKeyHash);
        Assert.False(string.IsNullOrWhiteSpace(pairing.ApiKeyHash));
        Assert.Equal(0, pairing.FailedAttempts);
        Assert.False(pairing.IsLocked);

        AuthAuditLog audit = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.PairFirstClinic,
            succeeded: true);
        Assert.Equal(customerId, audit.CustomerId);
        Assert.Equal(deviceId.ToString(), audit.DeviceId);
    }

    [Fact]
    public async Task Pair_NullCustomerId_RegistersDeviceWithOneFailedAttempt()
    {
        Guid deviceId = Guid.NewGuid();

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId: null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.PairingFailed, CorePushHttp.ErrorCodes(body));

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Null(pairing.CustomerId);
        Assert.Equal(1, pairing.FailedAttempts);
        Assert.False(string.IsNullOrWhiteSpace(pairing.ApiKeyHash));
        Assert.Null(pairing.RegistrationKeyHash);
    }

    [Fact]
    public async Task Pair_SecondNullCustomerId_IncrementsFailedAttempts()
    {
        Guid deviceId = Guid.NewGuid();
        string json = CorePushHttp.PairRequest(deviceId, customerId: null);

        await CorePushHttp.PostPairAsync(_client, json);
        var (response, body) = await CorePushHttp.PostPairAsync(_client, json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.PairingFailed, CorePushHttp.ErrorCodes(body));
        Assert.Equal(2, GetPairing(deviceId).FailedAttempts);
        Assert.Null(GetPairing(deviceId).CustomerId);
    }

    [Fact]
    public async Task Pair_MaxFailedAttempts_LocksDevice()
    {
        Guid deviceId = Guid.NewGuid();
        string json = CorePushHttp.PairRequest(deviceId, customerId: null);

        HttpResponseMessage? response = null;
        JsonDocument? body = null;
        for (int i = 0; i < DevicePairingDefaults.MaxFailedAttempts; i++)
            (response, body) = await CorePushHttp.PostPairAsync(_client, json);

        Assert.Equal(HttpStatusCode.Unauthorized, response!.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceLocked, CorePushHttp.ErrorCodes(body!));

        DevicePairing pairing = GetPairing(deviceId);
        Assert.True(pairing.IsLocked);
        Assert.Equal(DevicePairingDefaults.MaxFailedAttempts, pairing.FailedAttempts);
        Assert.Null(pairing.CustomerId);
    }

    [Fact]
    public async Task Pair_WithCustomerIdAfterFailures_SavesCustomerAndResetsAttempts()
    {
        Guid customerId = Guid.NewGuid();
        Guid deviceId = Guid.NewGuid();

        await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId: null));
        await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId: null));

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(customerId, CorePushHttp.Data(body).GetProperty("customer_id").GetGuid());

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Equal(customerId, pairing.CustomerId);
        Assert.Equal(0, pairing.FailedAttempts);
        Assert.False(pairing.IsLocked);
        Assert.NotNull(pairing.PairedAt);
    }

    [Fact]
    public async Task Pair_SecondDistinctCustomerOnSameDevice_Succeeds()
    {
        Guid deviceId = Guid.NewGuid();
        Guid customerA = Guid.NewGuid();
        Guid customerB = Guid.NewGuid();

        var (firstResponse, _) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerA));
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var (secondResponse, secondBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerB));

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Equal(customerB, CorePushHttp.Data(secondBody).GetProperty("customer_id").GetGuid());
        Assert.Equal(PairKinds.Additional, CorePushHttp.Data(secondBody).GetProperty("pair_kind").GetString());

        List<DevicePairing> pairings = GetPairings(deviceId);
        Assert.Equal(2, pairings.Count);
        Assert.Contains(pairings, item => item.CustomerId == customerA);
        Assert.Contains(pairings, item => item.CustomerId == customerB);
        Assert.All(pairings, item => Assert.Null(item.RegistrationKeyHash));

        AuthAuditLog additional = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.PairAdditionalClinic,
            succeeded: true);
        Assert.Equal(customerB, additional.CustomerId);
        Assert.Equal(deviceId.ToString(), additional.DeviceId);
    }

    [Fact]
    public async Task Pair_SameCustomerTwice_DoesNotCreateDuplicateRow()
    {
        Guid deviceId = Guid.NewGuid();
        Guid customerId = Guid.NewGuid();
        string json = CorePushHttp.PairRequest(deviceId, customerId);

        var (firstResponse, _) = await CorePushHttp.PostPairAsync(_client, json);
        var (secondResponse, _) = await CorePushHttp.PostPairAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Single(GetPairings(deviceId));
    }

    [Fact]
    public async Task Pair_ThirdDistinctCustomerOnSameDevice_ReturnsMaxCustomersReached()
    {
        Guid deviceId = Guid.NewGuid();

        for (int i = 0; i < DevicePairingDefaults.MaxCustomersPerDevice; i++)
        {
            var (response, _) = await CorePushHttp.PostPairAsync(
                _client,
                CorePushHttp.PairRequest(deviceId, Guid.NewGuid()));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var (failedResponse, failedBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Conflict, failedResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.MaxCustomersReached, CorePushHttp.ErrorCodes(failedBody));
        Assert.Equal(2, GetPairings(deviceId).Count(item => item.CustomerId is not null));
    }

    [Fact]
    public async Task Pair_FourthDeviceForCustomer_ReturnsMaxDevicesReached()
    {
        Guid customerId = Guid.NewGuid();

        for (int i = 0; i < DevicePairingDefaults.MaxDevicesPerCustomer; i++)
        {
            var (response, _) = await CorePushHttp.PostPairAsync(
                _client,
                CorePushHttp.PairRequest(Guid.NewGuid(), customerId));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Guid fourthDeviceId = Guid.NewGuid();
        var (failedResponse, failedBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(fourthDeviceId, customerId));

        Assert.Equal(HttpStatusCode.Conflict, failedResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.MaxDevicesReached, CorePushHttp.ErrorCodes(failedBody));
        Assert.Equal(1, GetPairing(fourthDeviceId).FailedAttempts);
    }

    [Fact]
    public async Task CorePush_WithoutJwt_Returns401()
    {
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(_client, json, attachCoreAuth: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_ValidCoreJwtAndMatchingCustomer_Returns200()
    {
        Guid customerId = Guid.NewGuid();
        var json = CorePushHttp.PushRequest(
            customerId,
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            json,
            attachCoreAuth: false,
            bearerToken: CorePushHttp.IssueCoreToken(_factory, customerId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_ValidCoreJwtAndMismatchedCustomer_Returns403()
    {
        Guid claimCustomerId = Guid.NewGuid();
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            json,
            attachCoreAuth: false,
            bearerToken: CorePushHttp.IssueCoreToken(_factory, claimCustomerId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Pair_WhenCrmRejectsCustomer_Returns403AndDoesNotPair()
    {
        Guid deviceId = Guid.NewGuid();

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, FakeCrmCustomerValidationClient.InvalidCustomerId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(AuthErrorCodes.CustomerInvalid, CorePushHttp.ErrorCodes(body));

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Null(pairing.CustomerId);
        Assert.Null(pairing.PairedAt);
        Assert.Equal(1, pairing.FailedAttempts);
        Assert.Null(pairing.RegistrationKeyHash);
    }

    private void AssertDeviceSession(JsonElement data, Guid customerId, Guid deviceId)
    {
        string? accessToken = data.GetProperty("access_token").GetString();
        string? refreshToken = data.GetProperty("refresh_token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(refreshToken));
        Assert.DoesNotContain('.', refreshToken!);

        DateTimeOffset expiresAt = data.GetProperty("expires_at").GetDateTimeOffset();
        Assert.InRange(
            expiresAt,
            DateTimeOffset.UtcNow.AddMinutes(9),
            DateTimeOffset.UtcNow.AddMinutes(11));

        JwtSecurityToken access = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        Assert.Equal(TestJwt.DeviceAudience, access.Audiences.Single());
        Assert.Equal(AuthTokenKinds.Device, Claim(access, SecurityClaimTypes.TokenKind));
        Assert.Equal(customerId.ToString("D"), Claim(access, SecurityClaimTypes.CustomerId));
        Assert.Equal("dentrooper360", Claim(access, SecurityClaimTypes.ProductId));
        Assert.Equal(deviceId.ToString("D"), Claim(access, SecurityClaimTypes.DeviceId));
        Assert.True(Guid.TryParse(Claim(access, SecurityClaimTypes.RegistrationId), out Guid regId));
        Assert.NotEqual(Guid.Empty, regId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        RegistrationRecoveryCredential recovery = db.RegistrationRecoveryCredentials
            .AsNoTracking()
            .Single(item => item.DevicePairingId == regId && item.RevokedAt == null);
        Assert.Equal(customerId, recovery.CustomerId);
        Assert.Equal(deviceId, recovery.DeviceId);
        Assert.Equal(64, recovery.CredentialHash.Length);
        Assert.InRange(
            recovery.ExpiresAt,
            DateTimeOffset.UtcNow.AddDays(364.9),
            DateTimeOffset.UtcNow.AddDays(365.1));
    }

    private static string Claim(JwtSecurityToken token, string type) =>
        token.Claims.Single(claim => claim.Type == type).Value;

    private DevicePairing GetPairing(Guid deviceId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return db.DevicePairings.AsNoTracking().Single(item => item.DeviceId == deviceId);
    }

    private List<DevicePairing> GetPairings(Guid deviceId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return db.DevicePairings.AsNoTracking().Where(item => item.DeviceId == deviceId).ToList();
    }
}
