using Clinic.Sync.Common.Tables;

namespace Clinic.Sync.Mobile.Pull.Orchestration;

public static class MobilePullTableRegistry
{
    public static IReadOnlyList<string> OrderedTableNames { get; } =
    [
        SyncTableNames.AppointmentTypes,
        SyncTableNames.Locations,
        SyncTableNames.ProviderWorkingHours,
        SyncTableNames.Patients,
        SyncTableNames.Appointments,
        SyncTableNames.Services,
        SyncTableNames.Payments,
        SyncTableNames.Recalls
    ];
}
