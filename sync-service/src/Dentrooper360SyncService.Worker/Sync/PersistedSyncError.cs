using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync;

/// <summary>
/// Text stored in sync state files. Transport exceptions stay in the service log.
/// </summary>
internal static class PersistedSyncError
{
    public const string DatabaseReadFailed = "CLINIC_DATABASE_READ_FAILED";
    public const string ApiUnreachable = "CLINIC_API_UNREACHABLE";
    public const string ApiTimeout = "CLINIC_API_TIMEOUT";
    public const string StepFailed = "SYNC_STEP_FAILED";

    public static string FromException(Exception exception) => exception switch
    {
        SqlException => DatabaseReadFailed,
        HttpRequestException => ApiUnreachable,
        TaskCanceledException => ApiTimeout,
        _ => StepFailed,
    };

    public static string FromMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return StepFailed;
        }

        if (ContainsTransportDetail(message))
        {
            return ApiUnreachable;
        }

        return message.Length > 300 ? message[..300] : message;
    }

    private static bool ContainsTransportDetail(string message) =>
        message.Contains("://", StringComparison.OrdinalIgnoreCase)
        || message.Contains("Server=", StringComparison.OrdinalIgnoreCase)
        || message.Contains("Login failed", StringComparison.OrdinalIgnoreCase)
        || message.Contains("SqlException", StringComparison.Ordinal)
        || message.Contains("Password=", StringComparison.OrdinalIgnoreCase);
}
