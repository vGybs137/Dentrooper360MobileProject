using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Core session endpoints of the Clinic API. Calls resolve the base URL from the active tenant runtime.
/// </summary>
public interface ICoreAuthApi
{
    /// <summary><c>GET api/auth/verify-customer</c> with the provisioning <c>X-Api-Key</c>.</summary>
    Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
        Guid customerId,
        string productId,
        string installationId,
        string? apiKey,
        CancellationToken cancellationToken);

    /// <summary><c>POST api/auth/refresh</c>; rotates the opaque Core refresh credential.</summary>
    Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary><c>POST api/auth/logout</c>; revokes the Core session that owns the refresh credential.</summary>
    Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes the Core session against an explicit clinic URL. Used when no tenant runtime is active.
    /// </summary>
    Task<bool> RevokeAsync(string refreshToken, string? clinicApiBaseUrl, CancellationToken cancellationToken) =>
        RevokeAsync(refreshToken, cancellationToken);
}
