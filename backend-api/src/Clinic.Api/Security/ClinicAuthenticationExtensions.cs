using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Clinic.Application.Security;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Api.Security;

public static class ClinicAuthenticationExtensions
{
    public static IServiceCollection AddClinicAuthentication(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, SessionContextAuthorizationHandler>();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = AuthSchemes.BearerSelector;
                options.DefaultChallengeScheme = AuthSchemes.BearerSelector;
            })
            .AddPolicyScheme(AuthSchemes.BearerSelector, AuthSchemes.BearerSelector, options =>
            {
                options.ForwardDefaultSelector = SelectBearerScheme;
            })
            .AddJwtBearer(AuthSchemes.CoreBearer)
            .AddJwtBearer(AuthSchemes.DeviceBearer);

        services.AddOptions<JwtBearerOptions>(AuthSchemes.CoreBearer)
            .Configure<IOptions<JwtOptions>, TimeProvider>((bearerOptions, jwtAccessor, timeProvider) =>
            {
                JwtOptions jwtOptions = jwtAccessor.Value;
                bearerOptions.MapInboundClaims = false;
                bearerOptions.TokenValidationParameters = BuildValidationParameters(
                    jwtOptions.Issuer,
                    jwtOptions.CoreAudience,
                    jwtOptions.CoreSigningKey,
                    timeProvider);
                bearerOptions.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateCoreTokenAsync
                };
            });

        services.AddOptions<JwtBearerOptions>(AuthSchemes.DeviceBearer)
            .Configure<IOptions<JwtOptions>, TimeProvider>((bearerOptions, jwtAccessor, timeProvider) =>
            {
                JwtOptions jwtOptions = jwtAccessor.Value;
                bearerOptions.MapInboundClaims = false;
                bearerOptions.TokenValidationParameters = BuildValidationParameters(
                    jwtOptions.Issuer,
                    jwtOptions.DeviceAudience,
                    jwtOptions.DeviceSigningKey,
                    timeProvider);
                bearerOptions.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateDeviceTokenAsync
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.CoreSession, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.CoreBearer);
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new SessionContextRequirement(SessionRequirementKind.Core));
            })
            .AddPolicy(AuthPolicies.DeviceSession, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.DeviceBearer);
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new SessionContextRequirement(SessionRequirementKind.Device));
            })
            .AddPolicy(AuthPolicies.ProviderSession, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.DeviceBearer);
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new SessionContextRequirement(SessionRequirementKind.Provider));
            })
            .AddPolicy(AuthPolicies.AuthenticatedSession, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.BearerSelector);
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new SessionContextRequirement(SessionRequirementKind.CoreOrDevice));
            })
            .SetDefaultPolicy(new AuthorizationPolicyBuilder(AuthSchemes.DeviceBearer)
                .RequireAuthenticatedUser()
                .AddRequirements(new SessionContextRequirement(SessionRequirementKind.Device))
                .Build());

        return services;
    }

    private static string SelectBearerScheme(HttpContext httpContext)
    {
        Endpoint? endpoint = httpContext.GetEndpoint();
        if (endpoint is not null)
        {
            IReadOnlyList<IAuthorizeData> authorizeMetadata =
                endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();

            for (int i = authorizeMetadata.Count - 1; i >= 0; i--)
            {
                string? policy = authorizeMetadata[i].Policy;
                if (string.Equals(policy, AuthPolicies.CoreSession, StringComparison.Ordinal))
                    return AuthSchemes.CoreBearer;

                if (string.Equals(policy, AuthPolicies.DeviceSession, StringComparison.Ordinal) ||
                    string.Equals(policy, AuthPolicies.ProviderSession, StringComparison.Ordinal))
                {
                    return AuthSchemes.DeviceBearer;
                }
            }
        }

        string? rawToken = ExtractBearerToken(httpContext.Request.Headers.Authorization);
        if (rawToken is not null && TryReadUnverifiedTokenKind(rawToken, out string? tokenKind) &&
            string.Equals(tokenKind, AuthTokenKinds.Core, StringComparison.Ordinal))
        {
            return AuthSchemes.CoreBearer;
        }

        return AuthSchemes.DeviceBearer;
    }

    private static TokenValidationParameters BuildValidationParameters(
        string issuer,
        string audience,
        string signingKey,
        TimeProvider timeProvider) =>
        new()
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            LifetimeValidator = (notBefore, expires, _, _) =>
            {
                if (expires is null)
                    return false;

                DateTime nowUtc = timeProvider.GetUtcNow().UtcDateTime;
                if (notBefore is not null && nowUtc < notBefore.Value)
                    return false;

                return nowUtc < expires.Value;
            }
        };

    private static async Task ValidateCoreTokenAsync(TokenValidatedContext context)
    {
        if (!HasValidHs256Header(context.SecurityToken) || context.Principal is null)
        {
            context.Fail("Invalid JWT header or algorithm.");
            return;
        }

        ClaimsPrincipal principal = context.Principal;
        string? tokenKind = principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value;
        if (!string.Equals(tokenKind, AuthTokenKinds.Core, StringComparison.Ordinal))
        {
            context.Fail("Invalid token_kind for Core session.");
            return;
        }

        string? sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        string? jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        string? sidText = principal.FindFirst(SecurityClaimTypes.SessionId)?.Value;
        string? customerText = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        string? productId = principal.FindFirst(SecurityClaimTypes.ProductId)?.Value;
        string? installationId = principal.FindFirst(SecurityClaimTypes.InstallationId)?.Value;

        if (!Guid.TryParse(sub, out Guid subGuid) || subGuid == Guid.Empty ||
            !Guid.TryParse(jti, out Guid jtiGuid) || jtiGuid == Guid.Empty ||
            !Guid.TryParse(sidText, out Guid sessionId) || sessionId == Guid.Empty ||
            !Guid.TryParse(customerText, out Guid customerId) || customerId == Guid.Empty ||
            subGuid != customerId ||
            string.IsNullOrWhiteSpace(productId))
        {
            context.Fail("Missing or invalid Core JWT claims.");
            return;
        }

        IServiceProvider services = context.HttpContext.RequestServices;
        TimeProvider timeProvider = services.GetRequiredService<TimeProvider>();
        ICoreSessionRepository coreSessions = services.GetRequiredService<ICoreSessionRepository>();
        IAuthContextAccessor authContext = services.GetRequiredService<IAuthContextAccessor>();

        CoreSessionRecord? session = await coreSessions.GetByIdAsync(
            sessionId,
            context.HttpContext.RequestAborted);

        DateTimeOffset now = timeProvider.GetUtcNow();
        if (session is null ||
            session.RevokedAt is not null ||
            session.ExpiresAt <= now ||
            session.CustomerId != customerId ||
            !string.Equals(session.ProductId, productId, StringComparison.Ordinal) ||
            !string.Equals(
                session.InstallationId ?? string.Empty,
                installationId ?? string.Empty,
                StringComparison.Ordinal))
        {
            context.Fail("Core session is missing, expired, revoked, or binding-mismatched.");
            return;
        }

        authContext.Core = new CoreAuthContext(
            session.Id,
            session.CustomerId,
            session.ProductId,
            session.InstallationId,
            session.ExpiresAt);
    }

    private static async Task ValidateDeviceTokenAsync(TokenValidatedContext context)
    {
        if (!HasValidHs256Header(context.SecurityToken) || context.Principal is null)
        {
            context.Fail("Invalid JWT header or algorithm.");
            return;
        }

        ClaimsPrincipal principal = context.Principal;
        string? tokenKind = principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value;
        if (!string.Equals(tokenKind, AuthTokenKinds.Device, StringComparison.Ordinal))
        {
            context.Fail("Invalid token_kind for Device session.");
            return;
        }

        if (principal.FindFirst(SecurityClaimTypes.SyncScope) is not null ||
            principal.FindFirst(SecurityClaimTypes.Role) is not null)
        {
            context.Fail("Legacy provider claims are not permitted in Device JWTs.");
            return;
        }

        string? sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        string? jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        string? sidText = principal.FindFirst(SecurityClaimTypes.SessionId)?.Value;
        string? regText = principal.FindFirst(SecurityClaimTypes.RegistrationId)?.Value;
        string? customerText = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        string? productId = principal.FindFirst(SecurityClaimTypes.ProductId)?.Value;
        string? deviceText = principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value;

        if (!Guid.TryParse(sub, out Guid subGuid) || subGuid == Guid.Empty ||
            !Guid.TryParse(jti, out Guid jtiGuid) || jtiGuid == Guid.Empty ||
            !Guid.TryParse(sidText, out Guid sessionId) || sessionId == Guid.Empty ||
            !Guid.TryParse(regText, out Guid registrationId) || registrationId == Guid.Empty ||
            !Guid.TryParse(customerText, out Guid customerId) || customerId == Guid.Empty ||
            !Guid.TryParse(deviceText, out Guid deviceId) || deviceId == Guid.Empty ||
            subGuid != deviceId ||
            string.IsNullOrWhiteSpace(productId))
        {
            context.Fail("Missing or invalid Device JWT claims.");
            return;
        }

        IServiceProvider services = context.HttpContext.RequestServices;
        TimeProvider timeProvider = services.GetRequiredService<TimeProvider>();
        IDeviceSessionRepository deviceSessions = services.GetRequiredService<IDeviceSessionRepository>();
        IDevicePairingRepository devicePairings = services.GetRequiredService<IDevicePairingRepository>();
        IProviderSessionService providerSessions = services.GetRequiredService<IProviderSessionService>();
        IAuthContextAccessor authContext = services.GetRequiredService<IAuthContextAccessor>();

        DateTimeOffset now = timeProvider.GetUtcNow();
        DeviceSessionRecord? session = await deviceSessions.GetByIdAsync(
            sessionId,
            context.HttpContext.RequestAborted);

        if (session is null ||
            session.RevokedAt is not null ||
            session.ExpiresAt <= now ||
            session.DevicePairingId != registrationId ||
            session.CustomerId != customerId ||
            session.DeviceId != deviceId ||
            !string.Equals(session.ProductId, productId, StringComparison.Ordinal))
        {
            context.Fail("Device session is missing, expired, revoked, or binding-mismatched.");
            return;
        }

        DevicePairingRecord? pairing = await devicePairings.GetByIdAsync(
            registrationId,
            context.HttpContext.RequestAborted);

        if (pairing is null ||
            pairing.PairedAt is null ||
            pairing.CustomerId != customerId ||
            pairing.DeviceId != deviceId ||
            !string.Equals(pairing.ProductId, productId, StringComparison.Ordinal) ||
            (pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now)))
        {
            context.Fail("Device registration is missing, unpaired, locked, or mismatched.");
            return;
        }

        DeviceAuthContext deviceContext = new(
            session.Id,
            session.DevicePairingId,
            session.CustomerId,
            session.ProductId,
            session.DeviceId,
            session.ExpiresAt);
        authContext.Device = deviceContext;

        Endpoint? endpoint = context.HttpContext.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            return;

        bool endpointRequiresProviderSession = EndpointRequiresPolicy(
            endpoint,
            AuthPolicies.ProviderSession);

        StringValues providerHeaders = context.HttpContext.Request.Headers[AuthHeaders.ProviderSession];
        if (providerHeaders.Count == 0)
        {
            if (endpointRequiresProviderSession)
                context.Fail("X-Provider-Session header is required.");

            return;
        }

        if (providerHeaders.Count > 1)
        {
            context.Fail("Multiple X-Provider-Session headers are not permitted.");
            return;
        }

        string? rawProviderSession = providerHeaders[0]?.Trim();
        if (string.IsNullOrWhiteSpace(rawProviderSession))
        {
            context.Fail("X-Provider-Session header is empty.");
            return;
        }

        ProviderSessionValidationResult providerResult = await providerSessions.ValidateAndTouchAsync(
            rawProviderSession,
            deviceContext,
            context.HttpContext.RequestAborted);

        if (providerResult.Status != ProviderSessionValidationStatus.Valid ||
            providerResult.Context is null)
        {
            context.Fail($"Provider session validation failed: {providerResult.Status}.");
            return;
        }

        authContext.Provider = providerResult.Context;
    }

    private static bool HasValidHs256Header(SecurityToken? securityToken)
    {
        if (securityToken is JwtSecurityToken jwtToken)
        {
            return string.Equals(jwtToken.Header.Alg, SecurityAlgorithms.HmacSha256, StringComparison.Ordinal) &&
                   jwtToken.ValidTo != DateTime.MinValue;
        }

        if (securityToken is Microsoft.IdentityModel.JsonWebTokens.JsonWebToken jsonWebToken)
        {
            return string.Equals(jsonWebToken.Alg, SecurityAlgorithms.HmacSha256, StringComparison.Ordinal) &&
                   jsonWebToken.ValidTo != DateTime.MinValue;
        }

        return false;
    }

    private static bool EndpointRequiresPolicy(Endpoint? endpoint, string policyName)
    {
        if (endpoint is null)
            return false;

        if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            return false;

        IReadOnlyList<IAuthorizeData> authorizeMetadata =
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();

        foreach (IAuthorizeData item in authorizeMetadata)
        {
            if (string.Equals(item.Policy, policyName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static string? ExtractBearerToken(StringValues authorizationHeaders)
    {
        if (authorizationHeaders.Count != 1)
            return null;

        string? header = authorizationHeaders[0];
        if (string.IsNullOrWhiteSpace(header) ||
            !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string token = header["Bearer ".Length..].Trim();
        return token.Length == 0 ? null : token;
    }

    private static bool TryReadUnverifiedTokenKind(string rawJwt, out string? tokenKind)
    {
        tokenKind = null;
        try
        {
            JwtSecurityTokenHandler handler = new();
            if (!handler.CanReadToken(rawJwt))
                return false;

            JwtSecurityToken parsed = handler.ReadJwtToken(rawJwt);
            tokenKind = parsed.Claims
                .FirstOrDefault(claim => claim.Type == SecurityClaimTypes.TokenKind)?.Value;
            return tokenKind is not null;
        }
        catch
        {
            return false;
        }
    }
}
