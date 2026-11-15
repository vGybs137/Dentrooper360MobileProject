namespace Clinic.Application.Auth.Crm;

public interface ICrmCustomerValidationClient
{
    Task<CrmCustomerValidationResult> ValidateAsync(
        string customerId,
        string productId,
        CancellationToken cancellationToken);
}
