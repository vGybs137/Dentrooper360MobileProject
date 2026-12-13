namespace Clinic.Application.Security.Tokens;

public static class IssuedSessionRefreshRecorder
{
    public static async Task<SessionRefreshIdentity> RecordAsync(
        IJwtTokenService tokens,
        ISessionRefreshTokenService store,
        string refreshToken,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken)
    {
        SessionRefreshIdentity identity = tokens.TryReadCoreRefresh(refreshToken)
            ?? tokens.TryReadDeviceRefresh(refreshToken)
            ?? throw new InvalidOperationException("Issued session refresh token could not be recorded.");

        await store.RegisterAsync(identity, issuedAt, cancellationToken);
        return identity;
    }
}
