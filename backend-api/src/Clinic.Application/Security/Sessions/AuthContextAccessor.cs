namespace Clinic.Application.Security.Sessions;

public sealed class AuthContextAccessor : IAuthContextAccessor
{
    public CoreAuthContext? Core { get; set; }

    public DeviceAuthContext? Device { get; set; }

    public ProviderAuthContext? Provider { get; set; }
}
