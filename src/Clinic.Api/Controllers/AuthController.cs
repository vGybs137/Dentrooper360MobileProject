using Clinic.Application.Auth.Services;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    IAuthService authService,
    IDevicePairingService pairingService,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshRequest> refreshValidator,
    IValidator<LogoutRequest> logoutValidator,
    IValidator<PairRequest> pairValidator,
    IValidator<SwitchClinicRequest> switchClinicValidator) : ControllerBase
{
    private readonly IAuthService _authService = authService;
    private readonly IDevicePairingService _pairingService = pairingService;
    private readonly IValidator<LoginRequest> _loginValidator = loginValidator;
    private readonly IValidator<RefreshRequest> _refreshValidator = refreshValidator;
    private readonly IValidator<LogoutRequest> _logoutValidator = logoutValidator;
    private readonly IValidator<PairRequest> _pairValidator = pairValidator;
    private readonly IValidator<SwitchClinicRequest> _switchClinicValidator = switchClinicValidator;

    [AllowAnonymous]
    [HttpPost("login")]
    public Task<ActionResult<ApiResponse<LoginResponse>>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _loginValidator,
            (payload, token) => _authService.LoginAsync(payload, token),
            cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public Task<ActionResult<ApiResponse<RefreshResponse>>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _refreshValidator,
            (payload, token) => _authService.RefreshAsync(payload, token),
            cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public Task<ActionResult<ApiResponse<object?>>> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _logoutValidator,
            (payload, token) => _authService.LogoutAsync(payload, token),
            cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("pair")]
    public Task<ActionResult<ApiResponse<PairResponse>>> Pair(
        [FromBody] PairRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _pairValidator,
            (payload, token) => _pairingService.PairAsync(payload, token),
            cancellationToken);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<AuthUserResponse>>> Me(CancellationToken cancellationToken)
    {
        ServiceResponse<AuthUserResponse> response = await _authService.GetCurrentUserAsync(User, cancellationToken);
        return ToActionResult(response);
    }

    [Authorize]
    [HttpGet("clinics")]
    public async Task<ActionResult<ApiResponse<ClinicsResponse>>> Clinics(CancellationToken cancellationToken)
    {
        ServiceResponse<ClinicsResponse> response = await _authService.ListClinicsAsync(User, cancellationToken);
        return ToActionResult(response);
    }

    [Authorize]
    [HttpPost("switch-clinic")]
    public Task<ActionResult<ApiResponse<SwitchClinicResponse>>> SwitchClinic(
        [FromBody] SwitchClinicRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _switchClinicValidator,
            (payload, token) => _authService.SwitchClinicAsync(User, payload, token),
            cancellationToken);
    }

    private async Task<ActionResult<ApiResponse<TResponse>>> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        IValidator<TRequest> validator,
        Func<TRequest, CancellationToken, Task<ServiceResponse<TResponse>>> action,
        CancellationToken cancellationToken)
    {
        ValidationResult validatorResult = await validator.ValidateAsync(request, cancellationToken);
        List<ValidationFailure> errors = [.. validatorResult.Errors.Where(error => error.Severity == Severity.Error)];

        if (errors.Count != 0)
        {
            return StatusCode(
                StatusCodes.Status422UnprocessableEntity,
                ApiResponse.Fail<TResponse>(errors.ConvertAll(error => new ResponseError
                {
                    Code = error.ErrorCode,
                    Message = error.ErrorMessage
                })));
        }

        ServiceResponse<TResponse> response = await action(request, cancellationToken);
        return ToActionResult(response);
    }

    private ActionResult<ApiResponse<TResponse>> ToActionResult<TResponse>(ServiceResponse<TResponse> response)
    {
        if (!response.Success)
        {
            return StatusCode(
                response.StatusCode,
                ApiResponse.Fail<TResponse>(response.Errors!));
        }

        if (response.StatusCode == StatusCodes.Status204NoContent)
            return NoContent();

        return StatusCode(response.StatusCode, ApiResponse.Success(response.Data));
    }
}
