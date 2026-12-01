namespace Clinic.Sync.Common;

/// <summary>
/// Client-facing sync failure text. Provider and SQL messages stay in the server log.
/// </summary>
public static class SyncClientError
{
    public const string Message = "The sync request could not be completed.";
}
