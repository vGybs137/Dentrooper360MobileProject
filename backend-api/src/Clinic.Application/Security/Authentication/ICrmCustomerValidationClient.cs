namespace Clinic.Application.Security.Authentication;

public interface ICrmCustomerValidationClient
{
    Task<CrmCustomerValidationResult> ValidateAsync(
        string customerId,
        string productId,
        CancellationToken cancellationToken);
}
