namespace Clinic.Application.Security.Authentication;

public interface IAuthProviderRepository
{
    Task<AuthProviderRecord?> GetByUsernameAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken);

    Task<AuthProviderRecord?> GetByIdAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken);

    Task<AuthProviderRecord?> GetIncludingDeactivatedByUsernameAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken) =>
        GetByUsernameAsync(customerId, username, cancellationToken);

    Task<AuthProviderRecord?> GetIncludingDeactivatedByIdAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken) =>
        GetByIdAsync(customerId, providerId, cancellationToken);

    Task UpdateLoginSuccessAsync(string providerId, DateTimeOffset succeededAt, CancellationToken cancellationToken);

    Task UpdateLoginFailureAsync(string providerId, DateTimeOffset failedAt, CancellationToken cancellationToken);

    Task UpdatePasswordHashAsync(string providerId, string passwordHash, CancellationToken cancellationToken);
}
