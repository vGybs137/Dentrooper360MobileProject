using System.Globalization;
using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Helpers;
using Clinic.Contracts.Auth;

namespace Clinic.Application.Auth.Services;

internal static class AuthUserMapper
{
    public static AuthUserResponse Map(AuthProviderRecord provider, string? currencySymbol = null) =>
        new()
        {
            Id = provider.Id,
            FullName = PersonFullNameComposer.Compose(provider.FirstName, provider.FatherName, provider.LastName),
            Email = provider.EmailAddress,
            CurrencySymbol = currencySymbol,
            Color = provider.Color,
            StartingHour = provider.WorkingHoursStart.ToString("HH:mm", CultureInfo.InvariantCulture),
            EndingHour = provider.WorkingHoursEnd.ToString("HH:mm", CultureInfo.InvariantCulture)
        };
}
