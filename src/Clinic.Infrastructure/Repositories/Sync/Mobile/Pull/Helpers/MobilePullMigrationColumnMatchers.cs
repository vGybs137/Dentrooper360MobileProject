using Clinic.Infrastructure.Persistence.Models;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;

internal static class MobilePullMigrationColumnMatchers
{
    internal static bool MatchesAny(AppointmentType type, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "name_en" => HasText(type.NameEn),
            "name_ar" => HasOptionalText(type.NameAr),
            "name_fr" => HasOptionalText(type.NameFr),
            "color" => type.Color is not null and not 0,
            _ => false
        });

    internal static bool MatchesAny(Location location, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "name_en" => HasText(location.NameEn),
            "name_ar" => HasOptionalText(location.NameAr),
            "name_fr" => HasOptionalText(location.NameFr),
            _ => false
        });

    internal static bool MatchesAny(ProviderWorkingHours workingHours, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "provider_id" => HasText(workingHours.ProviderId),
            "day_of_week" => true,
            "start_hour" => workingHours.StartHour != default,
            "end_hour" => workingHours.EndHour != default,
            _ => false
        });

    internal static bool MatchesAny(Patient patient, IReadOnlyList<string> columns)
    {
        Person person = patient.Person;

        return columns.Any(column => column.ToLowerInvariant() switch
        {
            "currency" => patient.CurrencyId is not null,
            "is_vip" => patient.IsVip,
            "file_date" => patient.FileDate is not null,
            "referral_source" => HasOptionalText(patient.ReferralSource),
            "balance" => patient.Balance != 0,
            "gender" => person.GenderId is not null,
            "blood_type" => person.BloodTypeId is not null,
            "title" => person.TitleId is not null,
            "first_name" => HasOptionalText(person.FirstName),
            "father_name" => HasOptionalText(person.FatherName),
            "last_name" => HasOptionalText(person.LastName),
            "birth_date" => person.BirthDate is not null,
            "address" => HasOptionalText(person.Address),
            "country_code" => HasOptionalText(person.CountryCode),
            "phone_number" => HasOptionalText(person.PhoneNumber),
            "email_address" => HasOptionalText(person.EmailAddress),
            "is_active" => person.IsActive,
            "profile_photo" => person.ProfilePhoto is { Length: > 0 },
            _ => false
        });
    }

    internal static bool MatchesAny(Appointment appointment, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "provider_id" => HasText(appointment.ProviderId),
            "patient_id" => appointment.PatientId is not null,
            "type_id" => HasOptionalText(appointment.TypeId),
            "location_id" => HasOptionalText(appointment.LocationId),
            "subject" => HasText(appointment.Subject),
            "status" => HasText(appointment.Status),
            "description" => HasOptionalText(appointment.Description),
            "start_time" => appointment.StartTime != default,
            "end_time" => appointment.EndTime != default,
            _ => false
        });

    internal static bool MatchesAny(Service service, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "provider_id" => HasText(service.ProviderId),
            "patient_id" => service.PatientId != Guid.Empty,
            "status" => HasText(service.Status.NameEn),
            "code" => HasOptionalText(service.Code),
            "name_en" => HasText(service.NameEn),
            "name_ar" => HasOptionalText(service.NameAr),
            "name_fr" => HasOptionalText(service.NameFr),
            "date" => service.Date != default,
            "note" => HasOptionalText(service.Note),
            "fee" => service.Fee != 0,
            "color" => service.Color is not null and not 0,
            "status_color" => service.Status.Color is not null and not 0,
            "posted_date" => service.PostedDate is not null,
            "is_posted" => service.IsPosted,
            _ => false
        });

    internal static bool MatchesAny(Payment payment, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "provider_id" => HasText(payment.ProviderId),
            "patient_id" => payment.PatientId != Guid.Empty,
            "type" => HasText(payment.Type.NameEn),
            "method" => HasText(payment.Method.NameEn),
            "currency" => HasText(payment.Currency.Symbol),
            "amount" => payment.Amount != 0,
            "date" => payment.Date != default,
            "description" => HasOptionalText(payment.Description),
            "is_active" => payment.IsActive,
            _ => false
        });

    internal static bool MatchesAny(Recall recall, IReadOnlyList<string> columns) =>
        columns.Any(column => column.ToLowerInvariant() switch
        {
            "provider_id" => HasText(recall.ProviderId),
            "patient_id" => recall.PatientId != Guid.Empty,
            "appointment_id" => recall.AppointmentId is not null,
            "service_code" => HasOptionalText(recall.ServiceCode),
            "service_name_en" => HasText(recall.ServiceNameEn),
            "service_name_ar" => HasOptionalText(recall.ServiceNameAr),
            "service_name_fr" => HasOptionalText(recall.ServiceNameFr),
            "interval" => recall.Interval != 0,
            "reminder_interval" => recall.ReminderInterval != 0,
            "date" => recall.Date != default,
            "due_date" => recall.DueDate != default,
            "note" => HasOptionalText(recall.Note),
            "is_active" => recall.IsActive,
            _ => false
        });

    private static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    private static bool HasOptionalText(string? value) => !string.IsNullOrEmpty(value);
}
