using System.Net;
using System.Security.Claims;
using Clinic.Application.Security;

namespace Clinic.Api.Security;

/// <summary>
/// Partition keys for the API rate limits. Authenticated sync is per clinic
/// (and per paired device when the token has one) so clinics behind one proxy
/// or NAT do not share a bucket. Anonymous calls fall back to the client
/// address, which is only the real client after forwarded-header processing.
/// </summary>
public static class ClientRateLimitKey
{
    public const string AuthPolicy = "auth";

    public const string SyncPolicy = "sync";

    public static string ForClient(HttpContext httpContext) =>
        Normalize(httpContext.Connection.RemoteIpAddress);

    public static string ForSync(HttpContext httpContext)
    {
        if (httpContext.User.Identity?.IsAuthenticated == true &&
            TryGuid(httpContext.User, SecurityClaimTypes.CustomerId, out Guid customer))
        {
            if (TryGuid(httpContext.User, SecurityClaimTypes.DeviceId, out Guid device) &&
                device != Guid.Empty)
            {
                return $"clinic:{customer:D}|device:{device:D}";
            }

            return $"clinic:{customer:D}";
        }

        return "ip:" + ForClient(httpContext);
    }

    public static string Normalize(IPAddress? address)
    {
        if (address is null)
            return "unknown";

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        return address.ToString();
    }

    private static bool TryGuid(ClaimsPrincipal user, string claimType, out Guid parsed) =>
        Guid.TryParse(user.FindFirst(claimType)?.Value, out parsed);
}
