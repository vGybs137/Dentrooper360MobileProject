namespace Clinic.Application.Security.Authentication;

public interface ICustomerDefaultCurrencyRepository
{
    Task<string?> GetDefaultCurrencySymbolAsync(Guid customerId, CancellationToken cancellationToken);
}
