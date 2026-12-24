namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Classifies Clinic API authentication failures by backend error code. HTTP status alone never
/// triggers a refresh or reprovisioning; it only marks transport and server failures as transient.
/// </summary>
public static class CoreAuthFailureClassifier
{
    public static CoreAuthFailureKind Classify(int statusCode, IReadOnlyList<string> errorCodes)
    {
        ArgumentNullException.ThrowIfNull(errorCodes);

        if (Has(errorCodes, CoreAuthErrorCodes.SessionRevoked)
            || Has(errorCodes, CoreAuthErrorCodes.RefreshTokenReuseDetected)
            || Has(errorCodes, CoreAuthErrorCodes.InvalidRefreshToken)
            || Has(errorCodes, CoreAuthErrorCodes.CustomerInvalid)
            || Has(errorCodes, CoreAuthErrorCodes.InvalidApiKey))
        {
            return CoreAuthFailureKind.Terminal;
        }

        if (Has(errorCodes, CoreAuthErrorCodes.RefreshTokenExpired)
            || Has(errorCodes, CoreAuthErrorCodes.SessionExpired))
        {
            return CoreAuthFailureKind.Expired;
        }

        if (Has(errorCodes, CoreAuthErrorCodes.AccessTokenExpired)
            || Has(errorCodes, CoreAuthErrorCodes.InvalidAccessToken))
        {
            return CoreAuthFailureKind.AccessTokenRejected;
        }

        if (Has(errorCodes, CoreAuthErrorCodes.CustomerValidationUnavailable)
            || statusCode is 0 or 408 or 429 or >= 500)
        {
            return CoreAuthFailureKind.Transient;
        }

        return CoreAuthFailureKind.Rejected;
    }

    /// <summary>The first recognised code, for diagnostics and the persisted block reason.</summary>
    public static string? PrimaryCode(IReadOnlyList<string> errorCodes) =>
        errorCodes.FirstOrDefault(code => !string.IsNullOrWhiteSpace(code));

    private static bool Has(IReadOnlyList<string> errorCodes, string code) =>
        errorCodes.Contains(code, StringComparer.Ordinal);
}
