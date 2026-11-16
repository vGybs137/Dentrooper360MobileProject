using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.Push.Abstraction;

namespace Dentrooper360SyncService.Sync.Core.Push.Sql;

public static class CorePushTableHandlers
{
    public static readonly (string TableName, string ProcedureName)[] Registrations =
    [
        (SyncTableNames.BloodTypes, "SP_ClaimPushBloodTypes"),
        (SyncTableNames.Genders, "SP_ClaimPushGenders"),
        (SyncTableNames.Locations, "SP_ClaimPushLocations"),
        (SyncTableNames.Currencies, "SP_ClaimPushCurrencies"),
        (SyncTableNames.Titles, "SP_ClaimPushTitles"),
        (SyncTableNames.AppointmentTypes, "SP_ClaimPushAppointmentTypes"),
        (SyncTableNames.ServiceStatuses, "SP_ClaimPushServiceStatuses"),
        (SyncTableNames.PaymentMethods, "SP_ClaimPushPaymentMethods"),
        (SyncTableNames.PaymentTypes, "SP_ClaimPushPaymentTypes"),
        (SyncTableNames.Persons, "SP_ClaimPushPersons"),
        (SyncTableNames.Providers, "SP_ClaimPushProviders"),
        (SyncTableNames.ProviderWorkingHours, "SP_ClaimPushProviderWorkingHours"),
        (SyncTableNames.Patients, "SP_ClaimPushPatients"),
        (SyncTableNames.Appointments, "SP_ClaimPushAppointments"),
        (SyncTableNames.Services, "SP_ClaimPushServices"),
        (SyncTableNames.Payments, "SP_ClaimPushPayments"),
        (SyncTableNames.Recalls, "SP_ClaimPushRecalls"),
    ];

    public static IEnumerable<ICorePushTableHandler> CreateDefault(ICoreDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        foreach (var (tableName, procedureName) in Registrations)
        {
            yield return new SqlCorePushTableHandler(database, tableName, procedureName);
        }
    }
}
