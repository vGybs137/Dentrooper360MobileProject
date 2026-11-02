namespace Dentrooper360SyncService.Sync.Common.Tables;

public static class SyncTableNames
{
    public const string Persons = "persons";
    public const string Patients = "patients";
    public const string Appointments = "appointments";

    public static readonly string[] CorePull =
    [
        Persons,
        Patients,
        Appointments,
    ];

    public const int CorePullLimit = 250;
}
