namespace Clinic.Sync.Common.Constants;

public static class SyncServerScope
{
    /// <summary>
    /// Owner of the shared catalogs. Genders, blood types, titles, and role ids
    /// stored under this customer are used by every clinic. Clinic sync can read
    /// them and must not create, change, or delete them.
    /// </summary>
    public static readonly Guid ServerCustomerId = Guid.Empty;

    public static readonly Guid ServerPersonId = Guid.Empty;

    public static readonly string ServerCoreId = "0";

    public static readonly string ServerId = $"{ServerCustomerId:D}@{ServerCoreId}";

    public static readonly DateTimeOffset ServerCreatedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
}
