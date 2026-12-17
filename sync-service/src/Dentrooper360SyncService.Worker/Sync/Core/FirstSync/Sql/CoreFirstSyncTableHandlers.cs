using Dentrooper360SyncService.Worker.Sync.Common.Tables;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Sql;

public static class CoreFirstSyncTableHandlers
{
    public static readonly (string TableName, string ProcedureName)[] Registrations =
    [
        (SyncTableNames.Locations, "SP_FirstSyncLocations"),
        (SyncTableNames.Currencies, "SP_FirstSyncCurrencies"),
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
}
