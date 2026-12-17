using Clinic.Application.Security.Authentication;

namespace Clinic.Tests.Infrastructure;

public sealed class FakeCrmCustomerValidationClient : ICrmCustomerValidationClient
{
    public const string ApiKey = "test-crm-api-key-16";

    public static readonly Guid InvalidCustomerId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

    public Task<CrmCustomerValidationResult> ValidateAsync(
        string customerId,
        string productId,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(customerId, out Guid parsed) && parsed == InvalidCustomerId)
            return Task.FromResult(CrmCustomerValidationResult.Invalid());

        return Task.FromResult(CrmCustomerValidationResult.Valid(customerId, productId));
    }
}
