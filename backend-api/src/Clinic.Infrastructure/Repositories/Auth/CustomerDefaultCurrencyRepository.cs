using Clinic.Application.Security.Authentication;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class CustomerDefaultCurrencyRepository(ClinicDbContext db) : ICustomerDefaultCurrencyRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<string?> GetDefaultCurrencySymbolAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        return await _db.CustomerDefaultCurrencies
            .AsNoTracking()
            .Where(item =>
                item.CustomerId == customerId &&
                item.DeletedAt == null)
            .Join(
                _db.Currencies.AsNoTracking(),
                item => item.CurrencyId,
                currency => currency.Id,
                (_, currency) => currency)
            .Where(currency => currency.DeletedAt == null)
            .Select(currency => currency.Symbol)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
