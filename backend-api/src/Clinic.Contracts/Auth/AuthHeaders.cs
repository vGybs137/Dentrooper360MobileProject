namespace Clinic.Contracts.Auth;

public static class AuthHeaders
{
    /// <summary>Clinical session transport header. Wire name is unchanged for mobile compatibility.</summary>
    public const string ProviderSession = "X-Provider-Session";

    /// <summary>Compatibility alias for <see cref="ProviderSession"/>.</summary>
    public const string OperatorSession = ProviderSession;
}
