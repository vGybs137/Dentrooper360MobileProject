namespace Dentrooper360SyncService.Sync.Common.Tables;

public static class SyncTableNames
{
    public const string BloodTypes = "blood_types";
    public const string Genders = "genders";
    public const string Locations = "locations";
    public const string Currencies = "currencies";
    public const string CustomerDefaultCurrencies = "customer_default_currencies";
    public const string Titles = "titles";
    public const string AppointmentTypes = "appointment_types";
    public const string ServiceStatuses = "service_statuses";
    public const string PaymentMethods = "payment_methods";
    public const string PaymentTypes = "payment_types";
    public const string Persons = "persons";
    public const string Providers = "providers";
    public const string ProviderWorkingHours = "provider_working_hours";
    public const string Patients = "patients";
    public const string Appointments = "appointments";
    public const string Services = "services";
    public const string Payments = "payments";
    public const string Recalls = "recalls";

    public static readonly string[] CorePull =
    [
        Persons,
        Patients,
        Appointments,
    ];

    public static readonly string[] CorePush =
    [
        BloodTypes,
        Genders,
        Locations,
        Currencies,
        CustomerDefaultCurrencies,
        Titles,
        AppointmentTypes,
        ServiceStatuses,
        PaymentMethods,
        PaymentTypes,
        Persons,
        Providers,
        ProviderWorkingHours,
        Patients,
        Appointments,
        Services,
        Payments,
        Recalls,
    ];

    /// <summary>
    /// Tables drained by first sync (direct Core reads). Excludes customer_default_currencies
    /// until a Core source procedure exists.
    /// </summary>
    public static readonly string[] CoreFirstSync =
    [
        BloodTypes,
        Genders,
        Locations,
        Currencies,
        Titles,
        AppointmentTypes,
        ServiceStatuses,
        PaymentMethods,
        PaymentTypes,
        Persons,
        Providers,
        ProviderWorkingHours,
        Patients,
        Appointments,
        Services,
        Payments,
        Recalls,
    ];

    public const int CorePullLimit = 250;

    public const int CorePushLimit = 250;

    /// <summary>
    /// One table cannot fill a push batch. Later tables, including payments, are claimed in the same cycle.
    /// </summary>
    public const int CorePushPerTableLimit = 100;

    /// <summary>
    /// Slots held back from tables that run before payments so a new payment is not left pending.
    /// </summary>
    public const int CorePushPaymentReserve = 50;

    /// <summary>Rows fetched from Core in one first-sync read.</summary>
    public const int CoreFirstSyncLimit = 1000;

    /// <summary>Maximum rows posted in one first-sync request. Matches the measured bulk flush.</summary>
    public const int CoreFirstSyncRowBudget = 2000;

    /// <summary>Maximum UTF-8 JSON size of one first-sync request, including a small envelope allowance.</summary>
    public const int CoreFirstSyncByteBudget = 8 * 1024 * 1024;
}
