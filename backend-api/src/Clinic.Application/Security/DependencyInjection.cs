using Clinic.Application.Auth;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Clinic.Application.Auth.Services;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Auth.Validation;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authorization;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using AuthDevicePairingService = Clinic.Application.Auth.Services.DevicePairingService;
using SecurityCrypto = Clinic.Application.Security.Crypto;

namespace Clinic.Application.Security;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Security module: session, pairing, clinics, crypto, audit, sync auth.
    /// </summary>
    public static IServiceCollection AddApplicationSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Secret),
                "Jwt:Secret is required.")
            .Validate(
                options => options.Secret.Length >= 32,
                "Jwt:Secret must be at least 32 characters.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Issuer),
                "Jwt:Issuer is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Audience),
                "Jwt:Audience is required.")
            .Validate(
                options => options.AccessTokenLifetimeMinutes is >= 1 and <= 60,
                "Jwt:AccessTokenLifetimeMinutes must be between 1 and 60.")
            .Validate(
                options => options.CoreAccessTokenLifetimeHours is >= 1 and <= 24,
                "Jwt:CoreAccessTokenLifetimeHours must be between 1 and 24.")
            .ValidateOnStart();

        services.AddOptions<CrmOptions>()
            .Bind(configuration.GetSection(CrmOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? uri) &&
                           (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp),
                "Crm:BaseUrl must be an absolute HTTP(S) URL.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ApiKey) && options.ApiKey.Length >= 16,
                "Crm:ApiKey is required and must be at least 16 characters. Store it in user secrets or environment variables.")
            .ValidateOnStart();

        services.AddOptions<SecurityOptions>()
            .Bind(configuration.GetSection(SecurityOptions.SectionName));

        services.AddSingleton<Argon2idPasswordHasher>();
        services.AddSingleton<Clinic.Application.Auth.Security.IPasswordHasher>(sp =>
            sp.GetRequiredService<Argon2idPasswordHasher>());
        services.AddSingleton<SecurityCrypto.IPasswordHasher>(sp =>
            sp.GetRequiredService<Argon2idPasswordHasher>());
        services.AddSingleton<SecurityCrypto.IProviderPasswordProtector, SecurityCrypto.ProviderPasswordProtector>();

        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();

        services.AddScoped<AuthService>();
        services.AddScoped<IAuthSessionService>(sp => sp.GetRequiredService<AuthService>());
        services.AddScoped<IClinicMembershipService>(sp => sp.GetRequiredService<AuthService>());

        services.AddScoped<IDevicePairingService, AuthDevicePairingService>();
        services.AddScoped<ICoreCustomerAuthService, CoreCustomerAuthService>();

        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RefreshRequest>, RefreshRequestValidator>();
        services.AddScoped<IValidator<LogoutRequest>, LogoutRequestValidator>();
        services.AddScoped<IValidator<PairRequest>, PairRequestValidator>();
        services.AddScoped<IValidator<SwitchClinicRequest>, SwitchClinicRequestValidator>();
        services.AddScoped<IValidator<UnpairClinicRequest>, UnpairClinicRequestValidator>();
        services.AddScoped<IValidator<VerifyCustomerRequest>, VerifyCustomerRequestValidator>();

        // Durable writer is registered in Infrastructure; NoOp is for isolated unit tests only.
        services.TryAddSingleton<IAuthAuditService, NoOpAuthAuditService>();
        services.AddSingleton<ISyncAuthorizationService, MobileSyncAuthorizationService>();

        return services;
    }
}
