using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Clinic.Tests.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Security;

public sealed class ClientAddressRateLimitTests : IClassFixture<RateLimitWebApplicationFactory>
{
    private const int Permit = 2;

    private readonly RateLimitWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ClientAddressRateLimitTests(RateLimitWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Auth_limit_follows_the_forwarded_client_behind_the_local_proxy()
    {
        HttpStatusCode[] firstClinic = await SendAsync(
            "/api/auth/refresh",
            "{}",
            connectionIp: "127.0.0.1",
            forwardedFor: "203.0.113.10",
            bearer: null,
            count: Permit);
        Assert.All(firstClinic, code => Assert.NotEqual(HttpStatusCode.TooManyRequests, code));

        using HttpResponseMessage blocked = await SendOnce(
            "/api/auth/refresh",
            "{}",
            connectionIp: "127.0.0.1",
            forwardedFor: "1.2.3.4, 203.0.113.10",
            bearer: null);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(blocked.Headers.RetryAfter?.ToString()));

        using HttpResponseMessage otherClinic = await SendOnce(
            "/api/auth/refresh",
            "{}",
            connectionIp: "127.0.0.1",
            forwardedFor: "1.2.3.4, 203.0.113.11",
            bearer: null);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherClinic.StatusCode);
    }

    [Fact]
    public async Task Auth_limit_ignores_a_forwarded_address_from_an_untrusted_peer()
    {
        for (int index = 0; index < Permit; index++)
        {
            using HttpResponseMessage allowed = await SendOnce(
                "/api/auth/refresh",
                "{}",
                connectionIp: "198.51.100.20",
                forwardedFor: $"203.0.113.{30 + index}",
                bearer: null);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        using HttpResponseMessage blocked = await SendOnce(
            "/api/auth/refresh",
            "{}",
            connectionIp: "198.51.100.20",
            forwardedFor: "203.0.113.99",
            bearer: null);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }

    [Fact]
    public async Task Sync_limit_is_per_clinic_and_anonymous_callers_use_the_real_client()
    {
        Guid clinicA = Guid.NewGuid();
        Guid clinicB = Guid.NewGuid();
        string tokenA = CorePushHttp.IssueCoreToken(_factory, clinicA);
        string tokenB = CorePushHttp.IssueCoreToken(_factory, clinicB);

        HttpStatusCode[] firstClinic = await SendAsync(
            "/api/sync/core/push",
            "{}",
            connectionIp: "198.51.100.40",
            forwardedFor: null,
            bearer: tokenA,
            count: Permit);
        Assert.All(firstClinic, code => Assert.NotEqual(HttpStatusCode.TooManyRequests, code));

        using HttpResponseMessage blocked = await SendOnce(
            "/api/sync/core/push",
            "{}",
            connectionIp: "198.51.100.40",
            forwardedFor: "203.0.113.77",
            bearer: tokenA);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);

        using HttpResponseMessage otherClinic = await SendOnce(
            "/api/sync/core/push",
            "{}",
            connectionIp: "198.51.100.40",
            forwardedFor: null,
            bearer: tokenB);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherClinic.StatusCode);

        HttpStatusCode[] anonymous = await SendAsync(
            "/api/sync/core/push",
            "{}",
            connectionIp: "127.0.0.1",
            forwardedFor: "203.0.113.60",
            bearer: null,
            count: Permit);
        Assert.All(anonymous, code => Assert.NotEqual(HttpStatusCode.TooManyRequests, code));

        using HttpResponseMessage anonymousBlocked = await SendOnce(
            "/api/sync/core/push",
            "{}",
            connectionIp: "::1",
            forwardedFor: "::ffff:203.0.113.60",
            bearer: null);
        Assert.Equal(HttpStatusCode.TooManyRequests, anonymousBlocked.StatusCode);

        using HttpResponseMessage otherAnonymous = await SendOnce(
            "/api/sync/core/push",
            "{}",
            connectionIp: "127.0.0.1",
            forwardedFor: "203.0.113.61",
            bearer: null);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherAnonymous.StatusCode);
    }

    private async Task<HttpStatusCode[]> SendAsync(
        string path,
        string json,
        string connectionIp,
        string? forwardedFor,
        string? bearer,
        int count)
    {
        HttpStatusCode[] codes = new HttpStatusCode[count];
        for (int index = 0; index < count; index++)
        {
            using HttpResponseMessage response = await SendOnce(path, json, connectionIp, forwardedFor, bearer);
            codes[index] = response.StatusCode;
        }

        return codes;
    }

    private Task<HttpResponseMessage> SendOnce(
        string path,
        string json,
        string connectionIp,
        string? forwardedFor,
        string? bearer)
    {
        HttpRequestMessage request = new(HttpMethod.Post, path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation(RateLimitWebApplicationFactory.ConnectionHeader, connectionIp);
        if (forwardedFor is not null)
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        if (bearer is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);

        return _client.SendAsync(request);
    }
}

public sealed class RateLimitWebApplicationFactory : CorePushWebApplicationFactory
{
    public const string ConnectionHeader = "X-Test-Connection-Ip";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimiting:AuthPermitLimit", "2");
        builder.UseSetting("RateLimiting:SyncPermitLimit", "2");
        builder.UseSetting("RateLimiting:SyncAnonymousPermitLimit", "2");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IStartupFilter, TestConnectionAddressStartupFilter>();
        });
    }

    private sealed class TestConnectionAddressStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    if (IPAddress.TryParse(context.Request.Headers[ConnectionHeader], out IPAddress? address))
                        context.Connection.RemoteIpAddress = address;

                    await nextMiddleware(context);
                });
                next(app);
            };
    }
}
