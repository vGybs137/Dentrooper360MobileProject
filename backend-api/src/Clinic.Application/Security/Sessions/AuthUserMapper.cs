using Clinic.Application.Security.Authentication;
using Clinic.Contracts.Auth;

namespace Clinic.Application.Security.Sessions;

internal static class AuthUserMapper
{
    public static AuthUserResponse Map(
        AuthProviderRecord provider,
        Guid? operatorId = null,
        string? currencySymbol = null,
        IssuedOperatorSession? issuedSession = null,
        OperatorAuthContext? activeSession = null) =>
        new()
        {
            Id = provider.Id,
            OperatorId = operatorId?.ToString("D"),
            CustomerId = provider.CustomerId.ToString(),
            FullName = PersonFullNameComposer.Compose(provider.FirstName, provider.FatherName, provider.LastName),
            Email = provider.EmailAddress,
            CurrencySymbol = currencySymbol,
            Color = provider.Color,
            SyncScope = MobileSyncScopeMapper.ToContract(provider.SyncScope),
            ScopeVersion = provider.ScopeVersion,
            RoleName = provider.RoleName,
            ProviderSessionId = issuedSession?.SessionId.ToString("D")
                ?? activeSession?.SessionId.ToString("D"),
            ProviderSessionToken = issuedSession?.RawToken,
            ProviderSessionExpiresAt = issuedSession?.ExpiresAt
                ?? activeSession?.ExpiresAt,
            ProviderSessionAbsoluteExpiresAt = issuedSession?.AbsoluteExpiresAt
                ?? activeSession?.AbsoluteExpiresAt
        };
}
