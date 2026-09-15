using Clinic.Application.Auth;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authorization;
using Clinic.Application.Security.Bridging;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinic.Application.Security;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the greenfield Security module.
    /// Password hashing and refresh tokens are owned here; Auth services adapt until later phases finish the rewrite.
    /// </summary>
    public static IServiceCollection AddApplicationSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddApplicationAuthCore(configuration);

        services.AddSingleton<IAccessTokenIssuer>(sp =>
            new LegacyAccessTokenIssuerAdapter(
                sp.GetRequiredService<Clinic.Application.Auth.Tokens.IJwtTokenService>()));

        services.AddScoped<IRefreshTokenIssuer>(sp =>
            new LegacyRefreshTokenIssuerAdapter(
                sp.GetRequiredService<Clinic.Application.Auth.Tokens.IRefreshTokenService>()));

        services.AddScoped<LegacyAuthFacadeAdapter>();
        services.AddScoped<IAuthSessionService>(sp => sp.GetRequiredService<LegacyAuthFacadeAdapter>());
        services.AddScoped<IClinicMembershipService>(sp => sp.GetRequiredService<LegacyAuthFacadeAdapter>());

        services.AddScoped<IDevicePairingService>(sp =>
            new LegacyDevicePairingAdapter(
                sp.GetRequiredService<Clinic.Application.Auth.Services.IDevicePairingService>()));

        // Durable writer is registered in Infrastructure (EfAuthAuditService).
        // Keep NoOp only when Infrastructure is not loaded (unit-test helpers).
        services.TryAddSingleton<IAuthAuditService, NoOpAuthAuditService>();
        services.AddSingleton<ISyncAuthorizationService, LegacySyncAuthorizationService>();

        return services;
    }
}
