using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Clinic.Api.Security;

public static class AuthSchemes
{
    public const string BearerSelector = JwtBearerDefaults.AuthenticationScheme;

    public const string CoreBearer = "CoreBearer";

    public const string DeviceBearer = "DeviceBearer";
}
