namespace Clinic.Application.Security.Sessions;

public interface IAuthContextAccessor
{
    CoreAuthContext? Core { get; set; }

    DeviceAuthContext? Device { get; set; }

    ProviderAuthContext? Provider { get; set; }
}
