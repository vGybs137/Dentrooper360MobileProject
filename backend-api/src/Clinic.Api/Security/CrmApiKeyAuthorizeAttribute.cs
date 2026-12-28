using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Clinic.Api.Security;

/// <summary>
/// Gates CRM-backed endpoints with the shared <c>X-Api-Key</c> secret.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class CrmApiKeyAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.Result is not null)
        {
            await next();
            return;
        }

        CrmOptions crm = context.HttpContext.RequestServices.GetRequiredService<IOptions<CrmOptions>>().Value;
        string? presented = context.HttpContext.Request.Headers[CrmOptions.ApiKeyHeaderName].FirstOrDefault()
            ?? context.HttpContext.Request.Headers[CrmOptions.AlternateApiKeyHeaderName].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(presented))
        {
            context.Result = new ObjectResult(
                ApiResponse.Fail<object?>(
                [
                    new ResponseError
                    {
                        Code = AuthErrorCodes.AuthenticationRequired,
                        Message = "CRM API key header is required."
                    }
                ]))
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        if (!SharedSecretComparer.Equals(presented, crm.ApiKey))
        {
            context.Result = new ObjectResult(
                ApiResponse.Fail<object?>(
                [
                    new ResponseError
                    {
                        Code = AuthErrorCodes.InvalidApiKey,
                        Message = "The provided CRM API key is invalid."
                    }
                ]))
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        await next();
    }
}
