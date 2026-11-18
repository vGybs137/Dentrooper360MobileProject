using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.FirstSync.Abstraction;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.Sql;

public static class CoreFirstSyncTableHandlers
{
    public static readonly (string TableName, string ProcedureName)[] Registrations =
    [
        (SyncTableNames.BloodTypes, "SP_FirstSyncBloodTypes"),
        (SyncTableNames.Genders, "SP_FirstSyncGenders"),
        (SyncTableNames.Locations, "SP_FirstSyncLocations"),
        (SyncTableNames.Currencies, "SP_FirstSyncCurrencies"),
        (SyncTableNames.Titles, "SP_FirstSyncTitles"),
        (SyncTableNames.AppointmentTypes, "SP_FirstSyncAppointmentTypes"),
        (SyncTableNames.ServiceStatuses, "SP_FirstSyncServiceStatuses"),
        (SyncTableNames.PaymentMethods, "SP_FirstSyncPaymentMethods"),
        (SyncTableNames.PaymentTypes, "SP_FirstSyncPaymentTypes"),
        (SyncTableNames.Persons, "SP_FirstSyncPersons"),
        (SyncTableNames.Providers, "SP_FirstSyncProviders"),
        (SyncTableNames.ProviderWorkingHours, "SP_FirstSyncProviderWorkingHours"),
        (SyncTableNames.Patients, "SP_FirstSyncPatients"),
        (SyncTableNames.Appointments, "SP_FirstSyncAppointments"),
        (SyncTableNames.Services, "SP_FirstSyncServices"),
        (SyncTableNames.Payments, "SP_FirstSyncPayments"),
        (SyncTableNames.Recalls, "SP_FirstSyncRecalls"),
    ];

    public static IEnumerable<ICoreFirstSyncTableHandler> CreateDefault(ICoreDatabase database)
    {
        foreach (var (tableName, procedureName) in Registrations)
        {
            yield return new SqlCoreFirstSyncTableHandler(database, tableName, procedureName);
        }
    }
}
