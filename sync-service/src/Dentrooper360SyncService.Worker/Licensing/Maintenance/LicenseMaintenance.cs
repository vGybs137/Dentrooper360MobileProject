using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Licensing.Reader;

namespace Dentrooper360SyncService.Worker.Licensing.Maintenance;

internal static class LicenseMaintenance
{
    public static bool IsDue(DateTime installationDate, DateTime serverDate, int maintenanceAfterDays)
    {
        var elapsedDays = (serverDate - installationDate).TotalDays;
        return elapsedDays >= maintenanceAfterDays;
    }

    public static async Task<bool> IsDueAsync(
        DecryptedLicenseDataRecord row,
        IServerDate serverDate,
        CancellationToken cancellationToken)
    {
        var installationDateLong = Convert.ToInt64(row.Column3);
        var maintenanceAfterDays = Convert.ToInt32(row.Column2);
        var clock = await serverDate.GetAsync(cancellationToken);
        return IsDue(new DateTime(installationDateLong), clock, maintenanceAfterDays);
    }
}
