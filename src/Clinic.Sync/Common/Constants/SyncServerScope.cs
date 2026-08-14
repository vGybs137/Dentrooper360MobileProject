namespace Clinic.Sync.Common.Constants;

public static class SyncServerScope
{
    public static readonly Guid ServerCustomerId = Guid.Empty;

    public static readonly Guid ServerPersonId = Guid.Empty;

    public static readonly string ServerCoreId = "0";

    public static readonly string ServerId = $"{ServerCustomerId:D}@{ServerCoreId}";

    public static readonly DateTimeOffset ServerCreatedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
}
