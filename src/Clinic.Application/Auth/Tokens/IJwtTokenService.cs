using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Tokens;

namespace Clinic.Application.Auth.Tokens;

public interface IJwtTokenService
{
    AccessTokenResult GenerateAccessToken(
        AuthProviderRecord provider,
        DateTimeOffset issuedAt,
        AccessTokenContext? context = null);
}
