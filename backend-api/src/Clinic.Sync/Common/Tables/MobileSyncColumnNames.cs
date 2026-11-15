namespace Clinic.Sync.Common.Tables;

public static class MobileSyncColumnNames
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> ColumnsByTable =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [SyncTableNames.AppointmentTypes] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "name_en", "name_ar", "name_fr", "color"
            },
            [SyncTableNames.Locations] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "name_en", "name_ar", "name_fr"
            },
            [SyncTableNames.ProviderWorkingHours] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "provider_id", "day_of_week", "start_hour", "end_hour"
            },
            [SyncTableNames.Patients] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "currency", "is_vip", "file_date", "referral_source", "balance", "gender", "blood_type", "title",
                "first_name", "father_name", "last_name", "birth_date", "address", "country_code",
                "phone_number", "email_address", "is_active", "profile_photo"
            },
            [SyncTableNames.Appointments] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "provider_id", "patient_id", "type_id", "location_id", "subject", "status",
                "description", "start_time", "end_time"
            },
            [SyncTableNames.Services] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "provider_id", "patient_id", "status", "code", "name_en", "name_ar", "name_fr", "date",
                "note", "fee", "color", "status_color", "posted_date", "is_posted"
            },
            [SyncTableNames.Payments] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "provider_id", "patient_id", "type", "method", "currency", "amount", "date",
                "description", "is_active"
            },
            [SyncTableNames.Recalls] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "provider_id", "patient_id", "appointment_id", "service_code", "service_name_en", "service_name_ar",
                "service_name_fr", "interval", "reminder_interval", "date", "due_date", "note", "is_active"
            }
        };

    public static bool IsSupported(string? tableName, string? columnName)
    {
        return tableName is not null &&
               columnName is not null &&
               ColumnsByTable.TryGetValue(tableName, out IReadOnlySet<string>? columns) &&
               columns.Contains(columnName);
    }

    public static IReadOnlyList<string> FilterSupported(string tableName, IEnumerable<string> columns)
    {
        if (!ColumnsByTable.TryGetValue(tableName, out IReadOnlySet<string>? allowed))
            return [];

        List<string> filtered = [];

        foreach (string column in columns)
        {
            if (allowed.Contains(column))
                filtered.Add(column);
        }

        return filtered;
    }
}
