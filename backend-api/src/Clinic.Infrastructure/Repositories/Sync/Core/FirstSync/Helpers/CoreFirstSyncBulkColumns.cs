namespace Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;

public static class CoreFirstSyncBulkColumns
{
    private static CoreFirstSyncBulkWriter.Column Col(string name, Type type, int? size = null) =>
        new(name, type, size);

    public static readonly CoreFirstSyncBulkWriter.Column[] Audit =
    [
        Col("created_by_provider_id", typeof(string), 450),
        Col("updated_by_provider_id", typeof(string), 450),
        Col("deleted_by_provider_id", typeof(string), 450),
        Col("created_at", typeof(DateTimeOffset)),
        Col("updated_at", typeof(DateTimeOffset)),
        Col("deleted_at", typeof(DateTimeOffset)),
        Col("last_synced_at", typeof(DateTimeOffset)),
        Col("last_modified_at", typeof(DateTimeOffset))
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Titles =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] BloodTypes =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name", typeof(string), 50),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Genders =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Locations =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Currencies =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("symbol", typeof(string), 50),
        Col("decimals", typeof(int)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] AppointmentTypes =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        Col("color", typeof(int)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] ServiceStatuses =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        Col("color", typeof(int)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] PaymentMethods =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] PaymentTypes =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("name_en", typeof(string), 50),
        Col("name_ar", typeof(string), 50),
        Col("name_fr", typeof(string), 50),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] CustomerDefaultCurrencies =
    [
        Col("id", typeof(Guid)),
        Col("customer_id", typeof(Guid)),
        Col("currency_id", typeof(string), 450),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Persons =
    [
        Col("id", typeof(Guid)),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("gender_id", typeof(string), 450),
        Col("blood_type_id", typeof(string), 450),
        Col("title_id", typeof(string), 450),
        Col("first_name", typeof(string), 75),
        Col("father_name", typeof(string), 75),
        Col("last_name", typeof(string), 75),
        Col("birth_date", typeof(DateOnly)),
        Col("address", typeof(string), 450),
        Col("country_code", typeof(string), 5),
        Col("phone_number", typeof(string), 50),
        Col("email_address", typeof(string), 150),
        Col("is_active", typeof(bool)),
        Col("profile_photo", typeof(byte[])),
        Col("profile_photo_updated_at", typeof(DateTimeOffset)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Providers =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("person_id", typeof(Guid)),
        Col("username", typeof(string), 15),
        // nvarchar(n) cannot exceed 4000, and nvarchar(max) cannot merge into varchar(max).
        // Password hashes are far shorter than 4000 characters.
        Col("password", typeof(string), 4000),
        Col("color", typeof(int)),
        Col("role_id", typeof(string), 64),
        Col("last_successful_login", typeof(DateTimeOffset)),
        Col("login_attempts", typeof(int)),
        Col("is_locked", typeof(bool)),
        Col("locked_until", typeof(DateTimeOffset)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] ProviderWorkingHours =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("provider_id", typeof(string), 450),
        Col("day_of_week", typeof(byte)),
        Col("start_hour", typeof(TimeOnly)),
        Col("end_hour", typeof(TimeOnly)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Patients =
    [
        Col("id", typeof(Guid)),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("person_id", typeof(Guid)),
        Col("currency_id", typeof(string), 450),
        Col("is_vip", typeof(bool)),
        Col("file_date", typeof(DateTimeOffset)),
        Col("referral_source", typeof(string), 150),
        Col("balance", typeof(int)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Appointments =
    [
        Col("id", typeof(Guid)),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("provider_id", typeof(string), 450),
        Col("patient_id", typeof(Guid)),
        Col("type_id", typeof(string), 450),
        Col("location_id", typeof(string), 450),
        Col("subject", typeof(string), 250),
        Col("status", typeof(string), 50),
        Col("description", typeof(string), 150),
        Col("start_time", typeof(DateTimeOffset)),
        Col("end_time", typeof(DateTimeOffset)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Services =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("provider_id", typeof(string), 450),
        Col("patient_id", typeof(Guid)),
        Col("status_id", typeof(string), 450),
        Col("code", typeof(string), 50),
        Col("name_en", typeof(string), 255),
        Col("name_ar", typeof(string), 255),
        Col("name_fr", typeof(string), 255),
        Col("date", typeof(DateTimeOffset)),
        Col("note", typeof(string)),
        Col("fee", typeof(float)),
        Col("color", typeof(int)),
        Col("posted_date", typeof(DateTimeOffset)),
        Col("is_posted", typeof(bool)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Payments =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("provider_id", typeof(string), 450),
        Col("patient_id", typeof(Guid)),
        Col("type_id", typeof(string), 450),
        Col("method_id", typeof(string), 450),
        Col("currency_id", typeof(string), 450),
        Col("amount", typeof(decimal)),
        Col("date", typeof(DateTimeOffset)),
        Col("description", typeof(string)),
        Col("is_active", typeof(bool)),
        .. Audit
    ];

    public static readonly CoreFirstSyncBulkWriter.Column[] Recalls =
    [
        Col("id", typeof(string), 450),
        Col("core_id", typeof(string), 150),
        Col("customer_id", typeof(Guid)),
        Col("provider_id", typeof(string), 450),
        Col("patient_id", typeof(Guid)),
        Col("appointment_id", typeof(Guid)),
        Col("service_code", typeof(string), 50),
        Col("service_name_en", typeof(string), 255),
        Col("service_name_ar", typeof(string), 255),
        Col("service_name_fr", typeof(string), 255),
        Col("interval", typeof(int)),
        Col("reminder_interval", typeof(int)),
        Col("date", typeof(DateTimeOffset)),
        Col("due_date", typeof(DateTimeOffset)),
        Col("note", typeof(string)),
        Col("is_active", typeof(bool)),
        .. Audit
    ];

    public static object?[] AuditValues(
        string createdByProviderId,
        string? updatedByProviderId,
        string? deletedByProviderId,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt,
        DateTimeOffset? deletedAt,
        DateTimeOffset lastSyncedAt,
        DateTimeOffset lastModifiedAt) =>
    [
        createdByProviderId,
        updatedByProviderId,
        deletedByProviderId,
        createdAt,
        updatedAt,
        deletedAt,
        lastSyncedAt,
        lastModifiedAt
    ];
}
