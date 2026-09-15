using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using System.Security.Claims;

namespace Clinic.Application.Auth.Services;

public interface IAuthService
{
    Task<ServiceResponse<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<ServiceResponse<RefreshResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);

    Task<ServiceResponse<object?>> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken);

    Task<ServiceResponse<AuthUserResponse>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken);

    Task<ServiceResponse<ClinicsResponse>> ListClinicsAsync(
        ClaimsPrincipal principal,
        string? deviceId,
        CancellationToken cancellationToken);

    Task<ServiceResponse<SwitchClinicResponse>> SwitchClinicAsync(
        ClaimsPrincipal principal,
        SwitchClinicRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResponse<object?>> UnpairClinicAsync(
        ClaimsPrincipal principal,
        UnpairClinicRequest request,
        CancellationToken cancellationToken);
}
