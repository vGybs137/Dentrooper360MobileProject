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
using SecurityCrypto = Clinic.Application.Security.Crypto;

namespace Clinic.Application.Security;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the greenfield Security module.
    /// Internally boots legacy Auth services and adapts them until later phases replace them.
    /// </summary>
    public static IServiceCollection AddApplicationSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddApplicationAuthCore(configuration);

        services.AddSingleton<SecurityCrypto.IPasswordHasher>(sp =>
            new LegacyPasswordHasherAdapter(
                sp.GetRequiredService<Clinic.Application.Auth.Security.IPasswordHasher>()));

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

        services.AddSingleton<IAuthAuditService, NoOpAuthAuditService>();
        services.AddSingleton<ISyncAuthorizationService, LegacySyncAuthorizationService>();

        return services;
    }
}
