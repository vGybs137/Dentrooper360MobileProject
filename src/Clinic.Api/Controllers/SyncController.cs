using Clinic.Contracts.Common;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Push.Records;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SyncController(IValidator<CorePushRequestPayload> corePushValidator, ICoreSyncService coreSyncService) : ControllerBase
{
    public readonly IValidator<CorePushRequestPayload> _corePushValidator = corePushValidator;
    public readonly ICoreSyncService _coreSyncService = coreSyncService;

    [HttpGet]
    public IActionResult Get()
    {
        return Ok();
    }

    [HttpPost("core/push")]
    public async Task<ActionResult<ApiResponse<CorePushResponsePayload>>> CorePush([FromBody] CorePushRequestPayload request, CancellationToken cancellationToken)
    {
        var validatorResult = await _corePushValidator.ValidateAsync(request, cancellationToken);

        List<ValidationFailure> errors = [.. validatorResult.Errors.Where(error => error.Severity == Severity.Error)];
        List<ValidationFailure> warnings = [.. validatorResult.Errors.Where(error => error.Severity == Severity.Warning)];

        if (errors.Count != 0)
        {
            return StatusCode(
                StatusCodes.Status422UnprocessableEntity,
                ApiResponse.Fail<CorePushResponsePayload>(errors.ConvertAll(error => new ResponseError
                {
                    Code = error.ErrorCode,
                    Message = error.ErrorMessage
                })));
        }

        var response = await _coreSyncService.PushAsync(request, warnings, cancellationToken);

        if (!response.Success)
        {
            return StatusCode(
                response.StatusCode,
                ApiResponse.Fail<CorePushResponsePayload>(response.Errors!));
        }

        return Ok(ApiResponse.Success(response.Data));
    }
}
