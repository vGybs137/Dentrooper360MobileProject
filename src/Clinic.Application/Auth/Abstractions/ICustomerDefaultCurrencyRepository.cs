namespace Clinic.Application.Auth.Abstractions;

public interface ICustomerDefaultCurrencyRepository
{
    Task<string?> GetDefaultCurrencySymbolAsync(Guid customerId, CancellationToken cancellationToken);
}
