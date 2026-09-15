using Clinic.Application.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Application.Auth;

/// <summary>
/// Auth types live under this namespace; host registration is
/// <see cref="Clinic.Application.Security.DependencyInjection.AddApplicationSecurity"/>.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationAuth(
        this IServiceCollection services,
        IConfiguration configuration) =>
        services.AddApplicationSecurity(configuration);
}
