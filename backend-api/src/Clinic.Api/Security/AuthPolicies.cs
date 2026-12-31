namespace Clinic.Api.Security;

public static class AuthPolicies
{
    public const string CoreSession = "CoreSession";

    public const string DeviceSession = "DeviceSession";

    public const string OperatorSession = "OperatorSession";

    /// <summary>Compatibility alias. Clinical authorization now uses <see cref="OperatorSession"/>.</summary>
    public const string ProviderSession = OperatorSession;

    public const string AuthenticatedSession = "AuthenticatedSession";
}
