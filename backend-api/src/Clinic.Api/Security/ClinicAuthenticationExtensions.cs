using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Api.Security;

public static class ClinicAuthenticationExtensions
{
    private const string AuthFailureDetailItemKey = "Clinic.AuthFailureDetail";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record AuthFailureDetail(int StatusCode, string Code, string Message);

    public static IServiceCollection AddClinicAuthentication(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, SessionContextAuthorizationHandler>();

        services.AddOptions<JwtOptions>()
            .Validate<IHostEnvironment>((options, env) =>
            {
                if (env.IsDevelopment() ||
                    string.Equals(env.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                return !JwtOptionsValidator.ContainsDevelopmentPlaceholder(options.CoreSigningKey) &&
                       !JwtOptionsValidator.ContainsDevelopmentPlaceholder(options.DeviceSigningKey);
            }, "Jwt:CoreSigningKey and Jwt:DeviceSigningKey must not use development placeholder values outside Development.");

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
                bearerOptions.Events = BuildBearerEvents(ValidateCoreTokenAsync, timeProvider);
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
                bearerOptions.Events = BuildBearerEvents(ValidateDeviceTokenAsync, timeProvider);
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
            .AddPolicy(AuthPolicies.OperatorSession, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.DeviceBearer);
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new SessionContextRequirement(SessionRequirementKind.Operator));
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

    private static JwtBearerEvents BuildBearerEvents(
        Func<TokenValidatedContext, Task> onTokenValidated,
        TimeProvider timeProvider) =>
        new()
        {
            OnAuthenticationFailed = context =>
            {
                if (context.HttpContext.Items.ContainsKey(AuthFailureDetailItemKey))
                    return Task.CompletedTask;

                string? rawToken = ExtractBearerToken(context.Request.Headers.Authorization);
                bool isExpired = context.Exception is SecurityTokenExpiredException
                    || (context.Exception is SecurityTokenInvalidLifetimeException
                        && rawToken is not null
                        && IsTokenPastExpiry(rawToken, timeProvider));

                SetFailureDetail(
                    context.HttpContext,
                    StatusCodes.Status401Unauthorized,
                    isExpired ? AuthErrorCodes.AccessTokenExpired : AuthErrorCodes.InvalidAccessToken,
                    isExpired ? "The access token has expired." : "The access token is invalid.");

                return Task.CompletedTask;
            },
            OnTokenValidated = onTokenValidated,
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (context.Response.HasStarted)
                    return;

                AuthFailureDetail detail = ResolveChallengeFailure(context.HttpContext);
                context.Response.StatusCode = detail.StatusCode;
                if (detail.StatusCode == StatusCodes.Status401Unauthorized)
                    context.Response.Headers.WWWAuthenticate = "Bearer";

                context.Response.ContentType = "application/json; charset=utf-8";
                ApiResponse<object?> body = ApiResponse.Fail<object?>(
                    [new ResponseError { Code = detail.Code, Message = detail.Message }]);
                await context.Response.WriteAsync(
                    JsonSerializer.Serialize(body, JsonOptions),
                    context.HttpContext.RequestAborted);
            },
            OnForbidden = async context =>
            {
                if (context.Response.HasStarted)
                    return;

                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";
                ApiResponse<object?> body = ApiResponse.Fail<object?>(
                    [
                        new ResponseError
                        {
                            Code = AuthErrorCodes.InsufficientPermissions,
                            Message = "Insufficient permissions for this resource."
                        }
                    ]);
                await context.Response.WriteAsync(
                    JsonSerializer.Serialize(body, JsonOptions),
                    context.HttpContext.RequestAborted);
            }
        };

    private static AuthFailureDetail ResolveChallengeFailure(HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(AuthFailureDetailItemKey, out object? stored) &&
            stored is AuthFailureDetail detail)
        {
            return detail;
        }

        string? rawBearer = ExtractBearerToken(httpContext.Request.Headers.Authorization);
        if (rawBearer is null)
        {
            if (httpContext.Request.Headers.Authorization.Count > 0)
            {
                return new AuthFailureDetail(
                    StatusCodes.Status401Unauthorized,
                    AuthErrorCodes.InvalidAccessToken,
                    "The Authorization header must contain a single Bearer access token.");
            }

            return new AuthFailureDetail(
                StatusCodes.Status401Unauthorized,
                AuthErrorCodes.AuthenticationRequired,
                "Bearer authentication is required.");
        }

        Endpoint? endpoint = httpContext.GetEndpoint();
        if (EndpointRequiresPolicy(endpoint, AuthPolicies.OperatorSession))
        {
            return new AuthFailureDetail(
                StatusCodes.Status401Unauthorized,
                AuthErrorCodes.ProviderSessionRequired,
                "A valid provider session is required.");
        }

        return new AuthFailureDetail(
            StatusCodes.Status401Unauthorized,
            AuthErrorCodes.InvalidAccessToken,
            "The access token is invalid.");
    }

    private static void FailWithDetail(
        TokenValidatedContext context,
        string code,
        string message)
    {
        SetFailureDetail(context.HttpContext, StatusCodes.Status401Unauthorized, code, message);
        context.Fail(message);
    }

    private static void SetFailureDetail(
        HttpContext httpContext,
        int statusCode,
        string code,
        string message) =>
        httpContext.Items[AuthFailureDetailItemKey] = new AuthFailureDetail(statusCode, code, message);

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
                    string.Equals(policy, AuthPolicies.OperatorSession, StringComparison.Ordinal))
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
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "Invalid JWT header or algorithm.");
            return;
        }

        ClaimsPrincipal principal = context.Principal;
        string? tokenKind = principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value;
        if (!string.Equals(tokenKind, AuthTokenKinds.Core, StringComparison.Ordinal))
        {
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "Invalid token_kind for Core session.");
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
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "Missing or invalid Core JWT claims.");
            return;
        }

        IServiceProvider services = context.HttpContext.RequestServices;
        TimeProvider timeProvider = services.GetRequiredService<TimeProvider>();
        ICoreSessionRepository coreSessions = services.GetRequiredService<ICoreSessionRepository>();
        IAuthContextAccessor authContext = services.GetRequiredService<IAuthContextAccessor>();

        CoreSessionRecord? session = await coreSessions.GetByIdAsync(
            sessionId,
            context.HttpContext.RequestAborted);

        if (session is null)
        {
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "The Core session could not be found.");
            return;
        }

        if (session.RevokedAt is not null)
        {
            FailWithDetail(context, AuthErrorCodes.SessionRevoked, "The Core session has been revoked.");
            return;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        if (session.ExpiresAt <= now)
        {
            FailWithDetail(context, AuthErrorCodes.SessionExpired, "The Core session has expired.");
            return;
        }

        if (session.CustomerId != customerId ||
            !string.Equals(session.ProductId, productId, StringComparison.Ordinal) ||
            !string.Equals(
                session.InstallationId ?? string.Empty,
                installationId ?? string.Empty,
                StringComparison.Ordinal))
        {
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "The Core session binding does not match.");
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
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "Invalid JWT header or algorithm.");
            return;
        }

        ClaimsPrincipal principal = context.Principal;
        string? tokenKind = principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value;
        if (!string.Equals(tokenKind, AuthTokenKinds.Device, StringComparison.Ordinal))
        {
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "Invalid token_kind for Device session.");
            return;
        }

        if (principal.FindFirst(SecurityClaimTypes.SyncScope) is not null ||
            principal.FindFirst(SecurityClaimTypes.Role) is not null)
        {
            FailWithDetail(
                context,
                AuthErrorCodes.InvalidAccessToken,
                "Legacy provider claims are not permitted in Device JWTs.");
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
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "Missing or invalid Device JWT claims.");
            return;
        }

        IServiceProvider services = context.HttpContext.RequestServices;
        TimeProvider timeProvider = services.GetRequiredService<TimeProvider>();
        IDeviceSessionRepository deviceSessions = services.GetRequiredService<IDeviceSessionRepository>();
        IDevicePairingRepository devicePairings = services.GetRequiredService<IDevicePairingRepository>();
        IOperatorSessionService operatorSessions = services.GetRequiredService<IOperatorSessionService>();
        IAuthContextAccessor authContext = services.GetRequiredService<IAuthContextAccessor>();
        IAuthAuditService audit = services.GetRequiredService<IAuthAuditService>();

        DateTimeOffset now = timeProvider.GetUtcNow();
        DeviceSessionRecord? session = await deviceSessions.GetByIdAsync(
            sessionId,
            context.HttpContext.RequestAborted);

        if (session is null)
        {
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "The device session could not be found.");
            return;
        }

        if (session.RevokedAt is not null)
        {
            FailWithDetail(context, AuthErrorCodes.SessionRevoked, "The device session has been revoked.");
            return;
        }

        if (session.ExpiresAt <= now)
        {
            FailWithDetail(context, AuthErrorCodes.SessionExpired, "The device session has expired.");
            return;
        }

        if (session.DevicePairingId != registrationId ||
            session.CustomerId != customerId ||
            session.DeviceId != deviceId ||
            !string.Equals(session.ProductId, productId, StringComparison.Ordinal))
        {
            FailWithDetail(context, AuthErrorCodes.InvalidAccessToken, "The device session binding does not match.");
            return;
        }

        DevicePairingRecord? pairing = await devicePairings.GetByIdAsync(
            registrationId,
            context.HttpContext.RequestAborted);

        if (pairing is null ||
            pairing.PairedAt is null ||
            pairing.CustomerId != customerId ||
            pairing.DeviceId != deviceId ||
            !string.Equals(pairing.ProductId, productId, StringComparison.Ordinal))
        {
            FailWithDetail(context, AuthErrorCodes.DeviceNotPaired, "The device is not paired to this clinic.");
            return;
        }

        if (pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now))
        {
            FailWithDetail(context, AuthErrorCodes.DeviceLocked, "The device is locked.");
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

        bool endpointRequiresOperatorSession = EndpointRequiresPolicy(
            endpoint,
            AuthPolicies.OperatorSession);

        StringValues providerHeaders = context.HttpContext.Request.Headers[AuthHeaders.ProviderSession];
        if (providerHeaders.Count == 0)
        {
            if (endpointRequiresOperatorSession)
            {
                FailWithDetail(
                    context,
                    AuthErrorCodes.ProviderSessionRequired,
                    "X-Provider-Session header is required.");
            }

            return;
        }

        if (providerHeaders.Count > 1)
        {
            FailWithDetail(
                context,
                AuthErrorCodes.ProviderSessionInvalid,
                "Multiple X-Provider-Session headers are not permitted.");
            return;
        }

        string? rawOperatorSession = providerHeaders[0]?.Trim();
        if (string.IsNullOrWhiteSpace(rawOperatorSession))
        {
            FailWithDetail(
                context,
                AuthErrorCodes.ProviderSessionInvalid,
                "X-Provider-Session header is empty.");
            return;
        }

        OperatorSessionValidationResult operatorResult = await operatorSessions.ValidateAndTouchAsync(
            rawOperatorSession,
            deviceContext,
            context.HttpContext.RequestAborted);

        if (operatorResult.Status != OperatorSessionValidationStatus.Valid ||
            operatorResult.Context is null)
        {
            if (!endpointRequiresOperatorSession)
                return;

            (string code, string message) = operatorResult.Status switch
            {
                OperatorSessionValidationStatus.Expired => (
                    AuthErrorCodes.ProviderSessionExpired,
                    "The provider session has expired."),
                OperatorSessionValidationStatus.Revoked => (
                    AuthErrorCodes.ProviderSessionRevoked,
                    "The provider session has been revoked."),
                OperatorSessionValidationStatus.BindingMismatch => (
                    AuthErrorCodes.ProviderSessionMismatch,
                    "The provider session does not match the active device registration."),
                OperatorSessionValidationStatus.ProviderDeactivated => (
                    AuthErrorCodes.ProviderDeactivated,
                    "The provider account is deactivated."),
                OperatorSessionValidationStatus.OperatorLocked => (
                    AuthErrorCodes.AccountLocked,
                    "The provider account is locked."),
                _ => (
                    AuthErrorCodes.ProviderSessionInvalid,
                    "The provider session is invalid.")
            };

            await audit.RecordAsync(
                new AuthAuditEvent
                {
                    EventType = AuthAuditEventType.OperatorSessionValidationFailed,
                    OccurredAt = now,
                    OperatorId = operatorResult.OperatorId,
                    ProviderId = operatorResult.ProviderId,
                    CustomerId = deviceContext.CustomerId,
                    DeviceId = deviceContext.DeviceId.ToString("D"),
                    SessionId = operatorResult.SessionId?.ToString("D"),
                    Succeeded = false,
                    FailureReason = code
                },
                context.HttpContext.RequestAborted);

            FailWithDetail(context, code, message);
            return;
        }

        authContext.Operator = operatorResult.Context;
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

    private static bool IsTokenPastExpiry(string rawJwt, TimeProvider timeProvider)
    {
        try
        {
            JwtSecurityTokenHandler handler = new();
            if (!handler.CanReadToken(rawJwt))
                return false;

            JwtSecurityToken parsed = handler.ReadJwtToken(rawJwt);
            return parsed.ValidTo != DateTime.MinValue
                && parsed.ValidTo <= timeProvider.GetUtcNow().UtcDateTime;
        }
        catch
        {
            return false;
        }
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
