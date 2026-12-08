using System.Net;
using System.Security.Claims;
using Clinic.Api.Security;
using Clinic.Application.Security;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Clinic.Tests.Security;

public sealed class ClientRateLimitKeyTests
{
    [Fact]
    public void ForClient_MapsIpv4MappedIpv6OntoTheSameKey()
    {
        IPAddress mapped = IPAddress.Parse("203.0.113.8").MapToIPv6();
        DefaultHttpContext context = new();
        context.Connection.RemoteIpAddress = mapped;

        Assert.Equal("203.0.113.8", ClientRateLimitKey.ForClient(context));
        Assert.Equal("203.0.113.8", ClientRateLimitKey.Normalize(IPAddress.Parse("203.0.113.8")));
    }

    [Fact]
    public void ForClient_UsesUnknownWhenTheConnectionHasNoAddress()
    {
        DefaultHttpContext context = new();

        Assert.Equal("unknown", ClientRateLimitKey.ForClient(context));
    }

    [Fact]
    public void ForSync_UsesTheClinicAndNotTheCallerAddress()
    {
        DefaultHttpContext context = Context(
            IPAddress.Parse("198.51.100.4"),
            new Claim(SecurityClaimTypes.CustomerId, "AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE"));

        Assert.Equal("clinic:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", ClientRateLimitKey.ForSync(context));
    }

    [Fact]
    public void ForSync_SplitsPairedDevicesOfTheSameClinic()
    {
        Guid customer = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid firstDevice = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Guid secondDevice = Guid.Parse("33333333-3333-3333-3333-333333333333");

        string first = ClientRateLimitKey.ForSync(Context(
            IPAddress.Loopback,
            new Claim(SecurityClaimTypes.CustomerId, customer.ToString("D")),
            new Claim(SecurityClaimTypes.DeviceId, firstDevice.ToString("D"))));
        string second = ClientRateLimitKey.ForSync(Context(
            IPAddress.Loopback,
            new Claim(SecurityClaimTypes.CustomerId, customer.ToString("D")),
            new Claim(SecurityClaimTypes.DeviceId, secondDevice.ToString("D"))));

        Assert.Equal($"clinic:{customer:D}|device:{firstDevice:D}", first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void ForSync_IgnoresAnUnauthenticatedCustomerClaim()
    {
        DefaultHttpContext context = new()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(SecurityClaimTypes.CustomerId, "11111111-1111-1111-1111-111111111111")
            ]))
        };
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");

        Assert.Equal("ip:203.0.113.9", ClientRateLimitKey.ForSync(context));
    }

    private static DefaultHttpContext Context(IPAddress address, params Claim[] claims)
    {
        DefaultHttpContext context = new()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"))
        };
        context.Connection.RemoteIpAddress = address;
        return context;
    }
}
