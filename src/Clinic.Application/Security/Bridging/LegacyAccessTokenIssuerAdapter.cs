using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security.Tokens;

namespace Clinic.Application.Security.Bridging;

public sealed class LegacyAccessTokenIssuerAdapter(IJwtTokenService legacy) : IAccessTokenIssuer
{
    private readonly IJwtTokenService _legacy = legacy;

    public AccessTokenResult GenerateAccessToken(
        AuthProviderRecord provider,
        DateTimeOffset issuedAt,
        AccessTokenContext? context = null) =>
        _legacy.GenerateAccessToken(provider, issuedAt, context);
}
