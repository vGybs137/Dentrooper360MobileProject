using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Clinic.Application.Auth.Services;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Auth.Validation;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Clinic.Contracts.Auth;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SecurityCrypto = Clinic.Application.Security.Crypto;

namespace Clinic.Application.Auth;

public static class DependencyInjection
{
    /// <summary>
    /// Legacy registration. Prefer <c>AddApplicationSecurity</c>.
    /// </summary>
    [Obsolete("Use AddApplicationSecurity from Clinic.Application.Security")]
    public static IServiceCollection AddApplicationAuth(
        this IServiceCollection services,
        IConfiguration configuration) =>
        AddApplicationAuthCore(services, configuration);

    /// <summary>
    /// Registers Auth implementations. Called by Security DI.
    /// </summary>
    public static IServiceCollection AddApplicationAuthCore(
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
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDevicePairingService, DevicePairingService>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RefreshRequest>, RefreshRequestValidator>();
        services.AddScoped<IValidator<LogoutRequest>, LogoutRequestValidator>();
        services.AddScoped<IValidator<PairRequest>, PairRequestValidator>();
        services.AddScoped<IValidator<SwitchClinicRequest>, SwitchClinicRequestValidator>();
        services.AddScoped<IValidator<UnpairClinicRequest>, UnpairClinicRequestValidator>();

        return services;
    }
}
