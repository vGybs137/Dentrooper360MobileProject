using Clinic.Application.Auth.Abstractions;

namespace Clinic.Application.Auth.Tokens;

public interface IJwtTokenService
{
    AccessTokenResult GenerateAccessToken(AuthProviderRecord provider, DateTimeOffset issuedAt);
}
