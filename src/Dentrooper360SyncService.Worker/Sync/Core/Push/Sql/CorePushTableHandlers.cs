using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.Push.Abstraction;

namespace Dentrooper360SyncService.Sync.Core.Push.Sql;

public static class CorePushTableHandlers
{
    public static IEnumerable<ICorePushTableHandler> CreateDefault(ICoreDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        // Slice 2a: only confirmed Core tables have claim SPs.
        yield return new SqlCorePushTableHandler(database, SyncTableNames.Locations, "SP_ClaimPushLocations");
        yield return new SqlCorePushTableHandler(database, SyncTableNames.Persons, "SP_ClaimPushPersons");
        yield return new SqlCorePushTableHandler(database, SyncTableNames.Providers, "SP_ClaimPushProviders");
        yield return new SqlCorePushTableHandler(database, SyncTableNames.Patients, "SP_ClaimPushPatients");
        yield return new SqlCorePushTableHandler(database, SyncTableNames.Appointments, "SP_ClaimPushAppointments");
    }
}
