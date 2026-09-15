using System.Security.Claims;
using Clinic.Application.Auth.Services;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Bridging;

/// <summary>
/// Single adapter over legacy <see cref="IAuthService"/> for session + clinic ports.
/// </summary>
public sealed class LegacyAuthFacadeAdapter(IAuthService legacy) :
    IAuthSessionService,
    IClinicMembershipService
{
    private readonly IAuthService _legacy = legacy;

    public Task<ServiceResponse<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken) =>
        _legacy.LoginAsync(request, cancellationToken);

    public Task<ServiceResponse<RefreshResponse>> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken) =>
        _legacy.RefreshAsync(request, cancellationToken);

    public Task<ServiceResponse<object?>> LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken) =>
        _legacy.LogoutAsync(request, cancellationToken);

    public Task<ServiceResponse<AuthUserResponse>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        _legacy.GetCurrentUserAsync(principal, cancellationToken);

    public Task<ServiceResponse<ClinicsResponse>> ListClinicsAsync(
        ClaimsPrincipal principal,
        string? deviceId,
        CancellationToken cancellationToken) =>
        _legacy.ListClinicsAsync(principal, deviceId, cancellationToken);

    public Task<ServiceResponse<SwitchClinicResponse>> SwitchClinicAsync(
        ClaimsPrincipal principal,
        SwitchClinicRequest request,
        CancellationToken cancellationToken) =>
        _legacy.SwitchClinicAsync(principal, request, cancellationToken);

    public Task<ServiceResponse<object?>> UnpairClinicAsync(
        ClaimsPrincipal principal,
        UnpairClinicRequest request,
        CancellationToken cancellationToken) =>
        _legacy.UnpairClinicAsync(principal, request, cancellationToken);
}
