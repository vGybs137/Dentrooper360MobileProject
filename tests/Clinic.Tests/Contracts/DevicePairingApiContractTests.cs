using System.Net;
using System.Text.Json;
using Clinic.Application.Auth;
using Clinic.Application.Auth.Security;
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
        Guid apiKey = Guid.NewGuid();

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, apiKey, customerId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal(deviceId, data.GetProperty("device_id").GetGuid());
        Assert.Equal(customerId, data.GetProperty("customer_id").GetGuid());
        Assert.True(data.GetProperty("paired_at").GetDateTimeOffset() <= DateTimeOffset.UtcNow);

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Equal(customerId, pairing.CustomerId);
        Assert.Equal(ApiKeyHasher.Hash(apiKey.ToString()), pairing.ApiKeyHash);
        Assert.NotEqual(apiKey.ToString(), pairing.ApiKeyHash);
        Assert.Equal(0, pairing.FailedAttempts);
        Assert.False(pairing.IsLocked);
    }

    [Fact]
    public async Task Pair_NullCustomerId_RegistersDeviceWithOneFailedAttempt()
    {
        Guid deviceId = Guid.NewGuid();
        Guid apiKey = Guid.NewGuid();

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, apiKey, customerId: null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.PairingFailed, CorePushHttp.ErrorCodes(body));

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Null(pairing.CustomerId);
        Assert.Equal(1, pairing.FailedAttempts);
        Assert.Equal(ApiKeyHasher.Hash(apiKey.ToString()), pairing.ApiKeyHash);
    }

    [Fact]
    public async Task Pair_SecondNullCustomerId_IncrementsFailedAttempts()
    {
        Guid deviceId = Guid.NewGuid();
        Guid apiKey = Guid.NewGuid();
        string json = CorePushHttp.PairRequest(deviceId, apiKey, customerId: null);

        await CorePushHttp.PostPairAsync(_client, json);
        var (response, body) = await CorePushHttp.PostPairAsync(_client, json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.PairingFailed, CorePushHttp.ErrorCodes(body));
        Assert.Equal(2, GetPairing(deviceId).FailedAttempts);
        Assert.Null(GetPairing(deviceId).CustomerId);
    }

    [Fact]
    public async Task Pair_FifthNullCustomerId_LocksDevice()
    {
        Guid deviceId = Guid.NewGuid();
        Guid apiKey = Guid.NewGuid();
        string json = CorePushHttp.PairRequest(deviceId, apiKey, customerId: null);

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
        Guid apiKey = Guid.NewGuid();

        await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, apiKey, customerId: null));
        await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, apiKey, customerId: null));

        var (response, body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, apiKey, customerId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(customerId, CorePushHttp.Data(body).GetProperty("customer_id").GetGuid());

        DevicePairing pairing = GetPairing(deviceId);
        Assert.Equal(customerId, pairing.CustomerId);
        Assert.Equal(0, pairing.FailedAttempts);
        Assert.False(pairing.IsLocked);
        Assert.NotNull(pairing.PairedAt);
    }

    [Fact]
    public async Task Pair_FourthDeviceForCustomer_ReturnsMaxDevicesReached()
    {
        Guid customerId = Guid.NewGuid();

        for (int i = 0; i < DevicePairingDefaults.MaxDevicesPerCustomer; i++)
        {
            var (response, _) = await CorePushHttp.PostPairAsync(
                _client,
                CorePushHttp.PairRequest(Guid.NewGuid(), Guid.NewGuid(), customerId));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Guid fourthDeviceId = Guid.NewGuid();
        var (failedResponse, failedBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(fourthDeviceId, Guid.NewGuid(), customerId));

        Assert.Equal(HttpStatusCode.Conflict, failedResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.MaxDevicesReached, CorePushHttp.ErrorCodes(failedBody));
        Assert.Equal(1, GetPairing(fourthDeviceId).FailedAttempts);
    }

    [Fact]
    public async Task CorePush_WithoutApiKey_Returns401()
    {
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(_client, json, attachCoreApiKey: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_UnpairedDeviceApiKey_Returns401()
    {
        DevicePairingSeed unpaired = AuthTestSeed.SeedDevicePairing(_factory);
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            json,
            attachCoreApiKey: false,
            apiKey: unpaired.ApiKey);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_ValidApiKeyAndMatchingCustomer_Returns200()
    {
        Guid customerId = Guid.NewGuid();
        DevicePairingSeed paired = AuthTestSeed.SeedDevicePairing(_factory, customerId);
        var json = CorePushHttp.PushRequest(
            customerId,
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            json,
            attachCoreApiKey: false,
            apiKey: paired.ApiKey);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_ValidApiKeyAndMismatchedCustomer_Returns403()
    {
        Guid pairedCustomerId = Guid.NewGuid();
        DevicePairingSeed paired = AuthTestSeed.SeedDevicePairing(_factory, pairedCustomerId);
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            json,
            attachCoreApiKey: false,
            apiKey: paired.ApiKey);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private DevicePairing GetPairing(Guid deviceId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return db.DevicePairings.AsNoTracking().Single(item => item.DeviceId == deviceId);
    }
}
