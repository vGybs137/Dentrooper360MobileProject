namespace Clinic.Sync.Common.Tables;

public static class MobileSyncTableNames
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        SyncTableNames.AppointmentTypes,
        SyncTableNames.Locations,
        SyncTableNames.ProviderWorkingHours,
        SyncTableNames.Patients,
        SyncTableNames.Appointments,
        SyncTableNames.Services,
        SyncTableNames.Payments,
        SyncTableNames.Recalls
    };

    public static bool IsSupported(string? tableName)
    {
        return tableName is not null && All.Contains(tableName);
    }
}
