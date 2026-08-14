namespace Clinic.Sync.Common.Helpers;

public static class CoreSyncIdHelper
{
    private const char Separator = '@';

    public static string BuildId(Guid customerId, string coreId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId.ToString());
        ArgumentException.ThrowIfNullOrWhiteSpace(coreId);

        var strCustomerId = customerId.ToString();

        return $"{strCustomerId}{Separator}{coreId}";
    }

    public static bool TryGetCoreId(
        string id,
        out string coreId)
    {
        coreId = string.Empty;

        if (string.IsNullOrWhiteSpace(id))
            return false;

        var separatorIndex = id.IndexOf(Separator);

        if (separatorIndex < 0 || separatorIndex == id.Length - 1)
            return false;

        coreId = id[(separatorIndex + 1)..];

        return true;
    }
}
