using Clinic.Domain.Enums;

namespace Clinic.Sync.Common.Tables;

public static class CorePullTableMap
{
    public static readonly SyncEntityType[] AllEntityTypes =
    [
        SyncEntityType.Person,
        SyncEntityType.Patient,
        SyncEntityType.Appointment
    ];

    public static bool TryGetEntityType(string? tableName, out SyncEntityType entityType)
    {
        entityType = default;

        if (string.Equals(tableName, SyncTableNames.Persons, StringComparison.OrdinalIgnoreCase))
        {
            entityType = SyncEntityType.Person;
            return true;
        }

        if (string.Equals(tableName, SyncTableNames.Patients, StringComparison.OrdinalIgnoreCase))
        {
            entityType = SyncEntityType.Patient;
            return true;
        }

        if (string.Equals(tableName, SyncTableNames.Appointments, StringComparison.OrdinalIgnoreCase))
        {
            entityType = SyncEntityType.Appointment;
            return true;
        }

        return false;
    }

    public static string GetTableName(SyncEntityType entityType)
    {
        return entityType switch
        {
            SyncEntityType.Person => SyncTableNames.Persons,
            SyncEntityType.Patient => SyncTableNames.Patients,
            SyncEntityType.Appointment => SyncTableNames.Appointments,
            _ => throw new ArgumentOutOfRangeException(nameof(entityType), entityType, "Entity type is not supported for core pull.")
        };
    }
}
