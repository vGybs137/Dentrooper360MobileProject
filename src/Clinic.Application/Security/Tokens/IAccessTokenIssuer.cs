using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Tokens;

namespace Clinic.Application.Security.Tokens;

/// <summary>
/// Issues short-lived access JWTs.
/// </summary>
public interface IAccessTokenIssuer
{
    AccessTokenResult GenerateAccessToken(
        AuthProviderRecord provider,
        DateTimeOffset issuedAt,
        AccessTokenContext? context = null);
}
