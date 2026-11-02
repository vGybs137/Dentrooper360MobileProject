using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Sessions;

public interface ICoreCustomerAuthService
{
    Task<ServiceResponse<VerifyCustomerResponse>> VerifyAsync(
        VerifyCustomerRequest request,
        CancellationToken cancellationToken);
}
