using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Application.Security.Crypto;

/// <summary>
/// Derives a per-customer/product HMAC key from the master JWT secret so core
/// session tokens are bound to the CRM identity that issued them.
/// </summary>
public static class CoreJwtKeyDeriver
{
    public static byte[] Derive(string masterSecret, string customerId, string productId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(masterSecret);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        string material = $"{masterSecret}\n{customerId.Trim()}\n{productId.Trim()}";
        return SHA256.HashData(Encoding.UTF8.GetBytes(material));
    }

    public static SymmetricSecurityKey CreateSecurityKey(
        string masterSecret,
        string customerId,
        string productId) =>
        new(Derive(masterSecret, customerId, productId));

    public static IEnumerable<SecurityKey> ResolveIssuerSigningKeys(
        string token,
        SecurityToken? securityToken,
        string masterSecret)
    {
        SymmetricSecurityKey fallback = new(Encoding.UTF8.GetBytes(masterSecret));
        try
        {
            JwtSecurityToken jwt = securityToken as JwtSecurityToken
                ?? new JwtSecurityTokenHandler().ReadJwtToken(token);

            string? tokenKind = jwt.Claims.FirstOrDefault(claim => claim.Type == SecurityClaimTypes.TokenKind)?.Value;

            if (tokenKind is not AuthTokenKinds.Core and not AuthTokenKinds.CoreRefresh)
                return [fallback];

            string? customerId = jwt.Claims.FirstOrDefault(claim => claim.Type == SecurityClaimTypes.CustomerId)?.Value;
            string? productId = jwt.Claims.FirstOrDefault(claim => claim.Type == SecurityClaimTypes.ProductId)?.Value;

            if (string.IsNullOrWhiteSpace(customerId) || string.IsNullOrWhiteSpace(productId))
                return [fallback];

            return [CreateSecurityKey(masterSecret, customerId, productId)];
        }
        catch (ArgumentException)
        {
            return [fallback];
        }
        catch (SecurityTokenException)
        {
            return [fallback];
        }
    }
}
