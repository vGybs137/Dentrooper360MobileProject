using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using System.Security.Claims;

namespace Clinic.Application.Security.Sessions;

public interface IAuthSessionService
{
    Task<ServiceResponse<AuthUserResponse>> LoginAsync(
        ClaimsPrincipal principal,
        LoginRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResponse<RefreshResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);

    Task<ServiceResponse<object?>> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken,
        string? providerSessionCredential = null);

    Task<ServiceResponse<AuthUserResponse>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken);
}
