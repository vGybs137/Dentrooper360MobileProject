using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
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
        if (!SharedSecretComparer.Equals(presented, crm.ApiKey))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        await next();
    }
}
