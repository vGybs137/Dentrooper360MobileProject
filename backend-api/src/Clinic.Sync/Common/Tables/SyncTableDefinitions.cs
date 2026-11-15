namespace Clinic.Sync.Common.Tables;

public static class SyncTableDefinitions
{
    public static readonly SyncTableDefinition BloodTypes =
        new(
            SyncTableNames.BloodTypes,
            10);

    public static readonly SyncTableDefinition Genders =
        new(
            SyncTableNames.Genders,
            20);

    public static readonly SyncTableDefinition Locations =
        new(
            SyncTableNames.Locations,
            30);

    public static readonly SyncTableDefinition Currencies =
        new(
            SyncTableNames.Currencies,
            40);

    public static readonly SyncTableDefinition CustomerDefaultCurrencies =
        new(
            SyncTableNames.CustomerDefaultCurrencies,
            45);

    public static readonly SyncTableDefinition Titles =
        new(
            SyncTableNames.Titles,
            50);

    public static readonly SyncTableDefinition AppointmentTypes =
        new(
            SyncTableNames.AppointmentTypes,
            100);

    public static readonly SyncTableDefinition ServiceStatuses =
        new(
            SyncTableNames.ServiceStatuses,
            110);

    public static readonly SyncTableDefinition PaymentMethods =
        new(
            SyncTableNames.PaymentMethods,
            120);

    public static readonly SyncTableDefinition PaymentTypes =
        new(
            SyncTableNames.PaymentTypes,
            130);

    public static readonly SyncTableDefinition Persons =
        new(
            SyncTableNames.Persons,
            500);

    public static readonly SyncTableDefinition Providers =
        new(
            SyncTableNames.Providers,
            510);

    public static readonly SyncTableDefinition ProviderWorkingHours =
        new(
            SyncTableNames.ProviderWorkingHours,
            515);

    public static readonly SyncTableDefinition Patients =
        new(
            SyncTableNames.Patients,
            520);

    public static readonly SyncTableDefinition Appointments =
        new(
            SyncTableNames.Appointments,
            600);

    public static readonly SyncTableDefinition Services =
        new(
            SyncTableNames.Services,
            700);

    public static readonly SyncTableDefinition Payments =
        new(
            SyncTableNames.Payments,
            710);

    public static readonly SyncTableDefinition Recalls =
        new(
            SyncTableNames.Recalls,
            800);
}
