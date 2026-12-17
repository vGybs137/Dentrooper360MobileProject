using Dentrooper360SyncService.Worker.Sync.Common.Tables;

namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;

public static class CorePushTableHandlers
{
    public static readonly (string TableName, string ProcedureName)[] Registrations =
    [
        (SyncTableNames.Locations, "SP_ClaimPushLocations"),
        (SyncTableNames.Currencies, "SP_ClaimPushCurrencies"),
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
}
