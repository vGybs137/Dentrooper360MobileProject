using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Licensing.Failure;

internal static class LicenseValidationFailure
{
    public static bool IsReadUnavailable(Exception exception) =>
        exception is SqlException or TimeoutException or InvalidOperationException;

    public static bool IsContentFailure(Exception exception) =>
        exception is FormatException
            or OverflowException
            or InvalidCastException
            or ArgumentException
            or InvalidOperationException
            or CryptographicException
            or DecoderFallbackException
        || exception.Message.StartsWith("Failed to decrypt", StringComparison.Ordinal)
        || exception.Message.StartsWith("Failed to encrypt", StringComparison.Ordinal);
}
